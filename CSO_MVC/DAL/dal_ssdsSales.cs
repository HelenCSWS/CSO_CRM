using System;
using System.Collections.Generic;
using System.Data;
using MySqlConnector;
using CSO_MVC.Models;

namespace CSO_MVC.DAL
{
    public class dal_ssdsSales
    {
        private readonly DBConnector _db = new DBConnector();

        // Execute the same query as the PHP version but return an open DataReader to the caller.
        // Caller is responsible for closing the reader (which will close the connection because of CloseConnection flag).
        public MySqlConnector.MySqlDataReader getUsersByCommissionType(int sale_month, int sale_year, int commission_type_id)
        {
            var sql = @"SELECT DISTINCT u.user_id, CONCAT(u.first_name, ' ', u.last_name) AS user_name
FROM users u
JOIN monthly_sales_commission_levels us ON u.user_id = us.user_id
WHERE YEAR(us.sale_date) = @saleYear AND MONTH(us.sale_date) = @saleMonth
  AND us.lkup_sales_commission_type_id = @commissionTypeId
  AND us.level_number = 0
AND u.deleted = 0
ORDER BY u.first_name";

            var conn = _db.GetConnection();
            conn.Open();
            var cmd = new MySqlConnector.MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@saleYear", sale_year);
            cmd.Parameters.AddWithValue("@saleMonth", sale_month);
            cmd.Parameters.AddWithValue("@commissionTypeId", commission_type_id);

            // Use CloseConnection so when caller closes the reader the connection is also closed.
            var reader = cmd.ExecuteReader(System.Data.CommandBehavior.CloseConnection);
            return reader;
        }

        // Mirrors PHP getTargetCommissionLeveInfo: returns rows from month_commission_levels for given month/year.
        // Caller receives an open MySqlDataReader and must dispose/close it (which will close the connection).
        public MySqlConnector.MySqlDataReader getTargetCommissionLeveInfo(int sale_month, int sale_year, int? user_id = null)
        {
            var sql = @"SELECT * FROM month_commission_levels
WHERE level_id = 1
  AND commission_rate = 0
  AND lkup_store_type_id = -1
  AND sale_month = @saleMonth
  AND sale_year = @saleYear";

            var conn = _db.GetConnection();
            conn.Open();
            var cmd = new MySqlConnector.MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@saleMonth", sale_month);
            cmd.Parameters.AddWithValue("@saleYear", sale_year);

            var reader = cmd.ExecuteReader(System.Data.CommandBehavior.CloseConnection);
            return reader;
        }

        // ── Helper: execute SQL and return a DataTable ──
        private DataTable ExecuteQuery(string sql, params (string name, object value)[] parameters)
        {
            var dt = new DataTable();
            using var conn = _db.GetConnection();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);
            foreach (var (name, value) in parameters)
                cmd.Parameters.AddWithValue(name, value);
            using var rdr = cmd.ExecuteReader();
            dt.Load(rdr);
            return dt;
        }

        // ── Helper: mirrors PHP isNewRule() ──
        private bool isNewRule(int saleYear, int saleMonth)
        {
            var saleDate = new DateTime(saleYear, saleMonth, 1);
            var newRuleDate = new DateTime(2011, 7, 31);
            return saleDate > newRuleDate;
        }

        // ── Helper: mirrors PHP getUserBonusType() ──
        private int getUserBonusType(int user_id, int sale_year, int sale_month)
        {
            var sql = @"SELECT lkup_sales_commission_type_id AS type_id
FROM monthly_sales_commission_levels
WHERE user_id = @userId AND level_number = 0
  AND YEAR(sale_date) = @saleYear AND MONTH(sale_date) = @saleMonth";

            var dt = ExecuteQuery(sql,
                ("@userId", user_id),
                ("@saleYear", sale_year),
                ("@saleMonth", sale_month));

            if (dt.Rows.Count <= 0) return 0;
            return Convert.ToInt32(dt.Rows[0]["type_id"]);
        }

        // ── Converted from PHP GetSalesReport() ──
        // Returns a SalesReportData object containing DataTables for each result set.
        // The PHP PagedDataSet is replaced by DataTable (SalesDetails) + TotalRecords count.
        public SalesReportData? GetSalesReport(int sale_month, int sale_year,
            int user_id = -1, int store_type_id = -1, int reportType = 1)
        {
            var rs = new SalesReportData();

            // ── Build dynamic filter fragments ──
             string userIdFilter = user_id == -1
                ? ""
                : "AND s.user_id = @userId";

            string storeTypeFilter = store_type_id == -1
                ? "AND s.lkup_store_type_id <> 6"
                : "AND s.lkup_store_type_id = @storeTypeId";

            if(reportType == 2)
            {
                storeTypeFilter = "AND s.lkup_store_type_id = 6";
            }
                

            string provinceFilter = store_type_id == 8
                ? "AND s.province_id = 2"
                : "AND s.province_id = 1";

            // Common parameters reused across queries
            var baseParams = new List<(string, object)>
            {
                ("@saleMonth", sale_month),
                ("@saleYear", sale_year)
            };
            if (user_id != -1) baseParams.Add(("@userId", user_id));
            if (store_type_id != -1) baseParams.Add(("@storeTypeId", store_type_id));
            var parms = baseParams.ToArray();

            // ── 1. user_details ──
            var sqlUserDetails = $@"SELECT DISTINCT u.user_id,
       CONCAT_WS(' ', u.first_name, u.last_name) AS name
FROM user_sales_summary s
INNER JOIN users u ON s.user_id = u.user_id
WHERE s.sale_month = @saleMonth AND s.sale_year = @saleYear
  {userIdFilter}
  {storeTypeFilter}
ORDER BY name";

            rs.UserDetails = ExecuteQuery(sqlUserDetails, parms);
            if (rs.UserDetails.Rows.Count <= 0)
                return null;

            // ── 2. store_type_details ──
            rs.StoreTypeDetails = ExecuteQuery(
                "SELECT lkup_store_type_id, caption, license_name FROM lkup_store_types");

            // ── 3. sales_details (reportType 1 = summary, 2 = detailed for Excel) ──
            string sqlSales;
            if (reportType == 1)
            {
                sqlSales = $@"
SELECT s.user_id, s.customer_id, s.licensee_no,
       l.license_name AS type, l.license_name, c.customer_name,
       c.billing_address_city AS city,
       CONCAT_WS(' ', CONCAT_WS('-', c.billing_address_unit, c.billing_address_street_number),
                  c.billing_address_street) AS address,
       SUM(cases_sold * case_value) AS total_cases,
       SUM(unit_sales) AS total_bts_sold,
       SUM(unit_sales * profit_per_unit) AS total_profit,
       SUM(unit_sales * price_winery) AS total_sales,
       SUM(unit_sales * price_per_unit) AS rt_sales,
       s.is_international
FROM ssds_sales s
INNER JOIN customers c ON c.customer_id = s.customer_id AND c.deleted = 0
INNER JOIN lkup_store_types l ON c.lkup_store_type_id = l.lkup_store_type_id
WHERE s.customer_id <> 0 AND s.wine_id <> 0
  AND MONTH(sale_date) = @saleMonth AND YEAR(sale_date) = @saleYear
  {userIdFilter} {storeTypeFilter} {provinceFilter}
GROUP BY customer_id, user_id
ORDER BY user_id, total_sales DESC, customer_name, c.licensee_number ASC";
            }
            else // reportType == 2
            {
                sqlSales = $@"
SELECT s.user_id, s.customer_id, s.licensee_no, l.license_name,
       c.customer_name, c.billing_address_city AS city,
       CONCAT_WS(' ', CONCAT_WS('-', c.billing_address_unit, c.billing_address_street_number),
                  c.billing_address_street) AS address,
       s.SKUA, s.wine_id, w.wine_name, b.size_value AS liters, cl.caption AS type,
       s.is_international, e.billing_address_country AS country,
       SUM(unit_sales) AS bottles_sold,
       ROUND(SUM((unit_sales / w.bottles_per_case) * s.case_value), 2) AS cases_sold,
       ROUND(SUM(unit_sales / w.bottles_per_case), 2) AS cases,
       SUM(unit_sales * s.profit_per_unit) AS total_profit,
       SUM(unit_sales * s.price_winery) AS total_sales,
       SUM(unit_sales * s.price_per_unit) AS rt_sales,
       s.profit_per_unit AS profit_per_bottle
FROM ssds_sales s
INNER JOIN customers c ON c.customer_id = s.customer_id AND c.deleted = 0
INNER JOIN lkup_store_types l ON c.lkup_store_type_id = l.lkup_store_type_id
INNER JOIN wines w ON w.wine_id = s.wine_id AND s.product_id = 1
INNER JOIN lkup_bottle_sizes b ON w.lkup_bottle_size_id = b.lkup_bottle_size_id
INNER JOIN estates e ON w.estate_id = e.estate_id
INNER JOIN lkup_wine_color_types cl ON w.lkup_wine_color_type_id = cl.lkup_wine_color_type_id
WHERE s.customer_id <> 0 AND s.wine_id <> 0
  AND MONTH(sale_date) = @saleMonth AND YEAR(sale_date) = @saleYear
  {userIdFilter} {storeTypeFilter} {provinceFilter}
  AND s.product_id = 1
GROUP BY customer_id, user_id, wine_id

UNION

SELECT s.user_id, s.customer_id, s.licensee_no, l.license_name,
       c.customer_name, c.billing_address_city AS city,
       CONCAT_WS(' ', CONCAT_WS('-', c.billing_address_unit, c.billing_address_street_number),
                  c.billing_address_street) AS address,
       s.SKUA, s.wine_id, w.beer_name AS wine_name, b.size_value AS liters, cl.caption AS type,
       s.is_international, e.billing_address_country AS country,
       SUM(unit_sales) AS bottles_sold,
       ROUND(SUM(cases_sold * s.case_value), 2) AS cases_sold,
       ROUND(SUM(cases_sold), 2) AS cases,
       SUM(unit_sales * s.profit_per_unit) AS total_profit,
       SUM(unit_sales * s.price_winery) AS total_sales,
       SUM(unit_sales * s.price_per_unit) AS rt_sales,
       s.profit_per_unit AS profit_per_bottle
FROM ssds_sales s
INNER JOIN customers c ON c.customer_id = s.customer_id AND c.deleted = 0
INNER JOIN lkup_store_types l ON c.lkup_store_type_id = l.lkup_store_type_id
INNER JOIN beers w ON w.beer_id = s.wine_id AND s.product_id = 2
INNER JOIN lkup_beer_sizes b ON w.lkup_beer_size_id = b.lkup_beer_size_id
INNER JOIN estates e ON w.estate_id = e.estate_id
INNER JOIN lkup_beer_types cl ON w.lkup_beer_type_id = cl.lkup_beer_type_id
WHERE s.customer_id <> 0 AND s.wine_id <> 0
  AND MONTH(sale_date) = @saleMonth AND YEAR(sale_date) = @saleYear
  {userIdFilter} {storeTypeFilter} {provinceFilter}
  AND s.product_id = 2
GROUP BY customer_id, user_id, wine_id

ORDER BY user_id ASC, customer_name ASC, licensee_no ASC,
         wine_name ASC, country ASC, is_international DESC";
            }

            rs.SalesDetails = ExecuteQuery(sqlSales, parms);
            rs.TotalRecords = rs.SalesDetails.Rows.Count;

            // ── 4. summary_details ──
            var sqlSummary = $@"
SELECT s.user_id, s.total_cases, s.total_units,
       s.total_canadian_profit, s.total_international_profit,
       s.total_profit, avg_profit_per_case,
       s.total_canadian_cases, s.total_international_cases,
       s.total_sales, s.total_retail
FROM user_sales_summary s
WHERE s.sale_month = @saleMonth AND s.sale_year = @saleYear
  {userIdFilter}
ORDER BY user_id, s.total_canadian_cases DESC";

            rs.SummaryDetails = ExecuteQuery(sqlSummary, parms);

            // ── 5. summary_real_cases (depends on commissionType) ──
            int commissionType = user_id != -1
                ? getUserBonusType(user_id, sale_year, sale_month)
                : 0;

            string sqlRealCases;
            if (commissionType == 2) // BCLDB
            {
                sqlRealCases = $@"
SELECT SUM(IF(is_international = 1, cases_sold, 0)) AS total_international_real_cases,
       SUM(cases_sold) AS total_real_cases
FROM ssds_sales s
WHERE s.customer_id <> 0 AND s.wine_id <> 0
  AND MONTH(s.sale_date) = @saleMonth AND YEAR(s.sale_date) = @saleYear
  {userIdFilter}
  AND lkup_store_type_id = 6
  {provinceFilter}
GROUP BY user_id
ORDER BY user_id";
            }
            else if (commissionType == 3) // BCLDB & licensee
            {
                sqlRealCases = $@"
SELECT total_international_cases AS total_international_real_cases
FROM user_sales_summary s
WHERE s.sale_month = @saleMonth AND s.sale_year = @saleYear
  {userIdFilter}
  AND lkup_store_type_id <> 6
  {provinceFilter}
GROUP BY user_id
ORDER BY user_id";
            }
            else
            {
                sqlRealCases = $@"
SELECT SUM(IF(is_international = 1, cases_sold, 0)) AS total_international_real_cases,
       SUM(cases_sold) AS total_real_cases
FROM ssds_sales s
WHERE s.customer_id <> 0 AND s.wine_id <> 0
  AND MONTH(s.sale_date) = @saleMonth AND YEAR(s.sale_date) = @saleYear
  {userIdFilter}
  AND lkup_store_type_id <> 6
  {provinceFilter}
GROUP BY user_id
ORDER BY user_id";
            }

            rs.SummaryRealCases = ExecuteQuery(sqlRealCases, parms);

            // ── 6. commission_details ──
            if (isNewRule(sale_year, sale_month))
                rs.CommissionDetails = GetSalesCommissionsReport(sale_month, sale_year, user_id);
            else
                rs.CommissionDetails = GetCommissionsReport(sale_month, sale_year, user_id, store_type_id);

            return rs;
        }

        // TODO: convert from PHP GetSpecialSalesReport
        public SalesReportData? GetSpecialSalesReport(int sale_month, int sale_year,
            int sheetType, int province_id, int reportType)
        {
            // Stub – returns null until the PHP stored-procedure / query is converted
            return null;
        }

        // TODO: convert from PHP GetSalesCommissionsReport
        public DataTable GetSalesCommissionsReport(int sale_month, int sale_year, int user_id)
        {
            return new DataTable();
        }

        // TODO: convert from PHP GetCommissionsReport
        public DataTable GetCommissionsReport(int sale_month, int sale_year, int user_id, int store_type_id)
        {
            return new DataTable();
        }
    }
}
