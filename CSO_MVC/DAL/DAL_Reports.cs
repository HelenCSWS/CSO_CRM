using CSO_MVC.BAL;
using CSO_MVC.CSHelpers;
using CSO_MVC.DAL;
using CSO_MVC.Models;
using DocumentFormat.OpenXml.Office2010.CustomUI;
using Microsoft.Extensions.Logging;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Data;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace CSO_MVC.DAL
{
   
    public class DAL_Reports
    {
        private readonly DBConnector _dbConnector = new DBConnector();
        private readonly ILogger<DAL_Reports> _logger;
        public List<CSWSEstate> GetCSWSProductBrand()
        {
            var result = new List<CSWSEstate>();

            var sql = @"SELECT estate_name, estate_id FROM estates
WHERE billing_address_country = 'CSWS Products' AND deleted = 0";

            using var conn = _dbConnector.GetConnection();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new CSWSEstate
                {
                    EstateId = reader.GetInt32("estate_id"),
                    EstateName = reader.GetString("estate_name")
                });
            }

            return result;
        }

        public List<int> GetMarketSalePeriod(int province, int? year = null)
        {
            var result = new List<int>();

            string sql;
            if (year == null)
            {
                sql = @"SELECT DISTINCT YEAR(sale_date) AS val
FROM ssds_sales
WHERE province_id = @provinceId
ORDER BY val";
            }
            else
            {
                sql = @"SELECT DISTINCT MONTH(sale_date) AS val
FROM ssds_sales
WHERE province_id = @provinceId
  AND YEAR(sale_date) = @year
ORDER BY val";
            }

            using var conn = _dbConnector.GetConnection();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@provinceId", province);
            if (year != null)
                cmd.Parameters.AddWithValue("@year", year.Value);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                if (!reader.IsDBNull(0))
                    result.Add(Convert.ToInt32(reader["val"]));
            }

            return result;
        }
        public List<CSWSProductOrderDetail> GetCSWSProductsOrders(int estate_id, DateTime from, DateTime to)
        {
            var result = new List<CSWSProductOrderDetail>();

            var estateFilter = string.Empty;
            var offConsientProduct = string.Empty;

            if (estate_id != 0)
            {
                estateFilter = " and co.estate_id = @estateId";
            }
            else
            {
                // take off starlino Rose (estate_id 247)
                offConsientProduct = " and co.estate_id != 247";
            }

            var datePeriod = " and (delivery_date >= @fromDate and delivery_date <= @toDate)";

            var sql = $@"SELECT delivery_date, p.province_id, p.province_name, p.short_name,
                        IFNULL(user_id, 0) AS user_id, IFNULL(user_name, 'Un Assigned') AS user_name,
                        customer_name, licensee_number, customer_Address, invoice_number,
                        SUM(ot.ordered_quantity) AS units_sold,
                        SUM(ot.ordered_quantity * ot.price_per_unit) AS price,
                        SUM(ot.ordered_quantity * ot.promotion_price) AS prom_price,
                        SUM(ot.ordered_quantity * ot.price_winery) AS wholesale,
                        payt.caption AS payType, co.estate_id, co.estate_name,
                        SUM(ot.ordered_quantity * ot.commission) AS bonus,
                        SUM(ot.cost_per_unit * ot.ordered_quantity) AS cost,
                        SUM(ROUND((ot.ordered_quantity * (ot.price_per_unit - ot.cost_per_unit - ot.commission)) * 0.35, 2)) AS profit,
                        SUM(ROUND((ot.ordered_quantity * (ot.promotion_price - ot.cost_per_unit)) * 0.35 - ot.commission, 2)) AS prom_profit
                        FROM cs_product_orders co
                        JOIN cs_product_order_items ot ON co.order_id = ot.order_id
                        JOIN lkup_payment_types payt ON co.lkup_payment_type_id = payt.lkup_payment_type_id
                        JOIN lkup_provinces p ON co.province_id = p.province_id
                        JOIN cs_products cp ON ot.product_id = cp.cs_product_id
                        WHERE co.deleted = 0 AND ot.deleted = 0" + estateFilter + datePeriod + offConsientProduct + @"
                        GROUP BY co.order_id
                        ORDER BY province_id, user_name, estate_id, delivery_date";

            using var conn = _dbConnector.GetConnection();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);

            if (estate_id != 0)
                cmd.Parameters.AddWithValue("@estateId", estate_id);

            cmd.Parameters.AddWithValue("@fromDate", from.Date);
            cmd.Parameters.AddWithValue("@toDate", to.Date);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var detail = new CSWSProductOrderDetail();

                detail.DeliveryDate = reader["delivery_date"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["delivery_date"]);
                detail.ProvinceId = reader["province_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["province_id"]);
                detail.ProvinceName = reader["province_name"] == DBNull.Value ? string.Empty : reader["province_name"].ToString()!;
                detail.ShortName = reader["short_name"] == DBNull.Value ? string.Empty : reader["short_name"].ToString()!;
                detail.UserId = reader["user_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["user_id"]);
                detail.UserName = reader["user_name"] == DBNull.Value ? "Un Assigned" : reader["user_name"].ToString()!;
                detail.CustomerName = reader["customer_name"] == DBNull.Value ? string.Empty : reader["customer_name"].ToString()!;
                detail.LicenseeNumber = reader["licensee_number"] == DBNull.Value ? string.Empty : reader["licensee_number"].ToString()!;
                detail.CustomerAddress = reader["customer_Address"] == DBNull.Value ? string.Empty : reader["customer_Address"].ToString()!;
                detail.InvoiceNumber = reader["invoice_number"] == DBNull.Value ? string.Empty : reader["invoice_number"].ToString()!;
                detail.UnitsSold = reader["units_sold"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["units_sold"]);
                detail.Price = reader["price"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["price"]);
                detail.PromPrice = reader["prom_price"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["prom_price"]);
                detail.Wholesale = reader["wholesale"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["wholesale"]);
                detail.PayType = reader["payType"] == DBNull.Value ? string.Empty : reader["payType"].ToString()!;
                detail.EstateId = reader["estate_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["estate_id"]);
                detail.EstateName = reader["estate_name"] == DBNull.Value ? string.Empty : reader["estate_name"].ToString()!;
                detail.Bonus = reader["bonus"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["bonus"]);
                detail.Cost = reader["cost"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["cost"]);
                detail.Profit = reader["profit"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["profit"]);
                detail.PromProfit = reader["prom_profit"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["prom_profit"]);

                result.Add(detail);
            }

            return result;
        }

        public decimal GetTotalStoppers(string invoiceNumber)
        {
            var sql = @"SELECT IFNULL(SUM(ot.ordered_quantity), 0) AS total_stoppers
FROM cs_product_order_items ot
JOIN cs_product_orders co ON co.order_id = ot.order_id
JOIN cs_products cp ON cp.cs_product_id = ot.product_id
WHERE co.invoice_number = @invoiceNo
  AND cp.is_stopper = 1
  AND ot.deleted = 0";

            using var conn = _dbConnector.GetConnection();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@invoiceNo", invoiceNumber);

            var result = cmd.ExecuteScalar();
            return result == DBNull.Value ? 0 : Convert.ToDecimal(result);
        }

        public DataTable Get_LCBOSalesDataByWeek(string start_yearWeek, string end_yearWeek)
        {
            try
            {
                string sqlCommand = "SELECT year_week, product_name, skua, sum(unit_sales) units, sum(cases_sold) cases," +
                    "customer_name, c.licensee_number, billing_address_street address, billing_address_city city, billing_address_postalcode postal_code" +
                    " FROM ssds_sales_on s, customers c" +
                    " WHERE S.year_week BETWEEN @start_yearWeek AND @end_yearWeek" +
                    " AND s.customer_id =c.customer_id" +
                    " GROUP BY s.customer_id" +
                    " ORDER BY product_name, c.customer_name";

                Dictionary<string, string> parameters = new()
                {
                    { "start_yearWeek", start_yearWeek },
                    { "end_yearWeek", end_yearWeek }
                };
                DataTable dt = _dbConnector.GetDataFromDatabase(false, sqlCommand, parameters);
                return dt;
            }
            catch (Exception ex)
            {

                return null;
            }
        }
      

        public DataTable Get_InventoryDetails(int province_id=5)
        {
            string sqlCommand = "";

            try
            {
                 sqlCommand = @"
                                    SELECT 
                                        ol.*, 
                                        c.billing_address_street address, 
                                        c.billing_address_city city, 
                                        c.district_no dist,
                                        c.class,
                                        u.first_name,
                                        u.user_color
                                    FROM on_lcbo_inventory ol
                                    LEFT JOIN customers c 
                                        ON ol.licensee_number = c.licensee_number
                                        AND c.lkup_store_type_id = 25
                                        AND c.deleted = 0
                                    LEFT JOIN users_customers uc 
                                        ON c.customer_id = uc.customer_id
                                    LEFT JOIN users u 
                                        ON uc.user_id = u.user_id
     
                                    WHERE ol.licensee_number <900
                                    AND     ol.import_date = (
                                        SELECT MAX(import_date)
                                        FROM on_lcbo_inventory)
      -- and ol.licensee_number =101  -- for test only
                                    order by  CAST(ol.licensee_number AS UNSIGNED), sku
                                    ";

                if (province_id == 3)
                {
                     sqlCommand = @"
                                    SELECT
                                        dp.sku,
                                        dp.product_name,
                                        dp.display_index,
                                        COALESCE(ol.bottle_on_hand, 0) AS bottle_on_hand,
                                        ol.licensee_number,
                                        c.billing_address_street AS address,
                                        c.billing_address_city AS city
                                    FROM distribution_products dp

                                    LEFT JOIN mb_inventory ol
                                        ON dp.sku = ol.sku
                                        AND ol.import_date = (
                                            SELECT MAX(import_date)
                                            FROM mb_inventory
                                        )

                                    INNER JOIN customers c
                                        ON ol.licensee_number = c.licensee_number
                                        AND c.lkup_store_type_id = 15
                                        AND c.deleted = 0

                                    WHERE
                                        dp.province_id = 3

                                    ORDER BY
                                        CAST(ol.licensee_number AS UNSIGNED),
                                        dp.display_index;
                                                                    ";
                }
                else if(province_id == 5) //ON LCBO
                {
                    sqlCommand = @"
                                    SELECT 
                                        ol.*, 
                                        c.billing_address_street address, 
                                        c.billing_address_city city, 
                                        c.district_no dist,
                                        c.class,
                                        u.first_name,
                                        u.user_color
                                    FROM on_lcbo_inventory ol
                                    LEFT JOIN customers c 
                                        ON ol.licensee_number = c.licensee_number
                                        AND c.lkup_store_type_id = 25
                                        AND c.deleted = 0
                                    LEFT JOIN users_customers uc 
                                        ON c.customer_id = uc.customer_id
                                    LEFT JOIN users u 
                                        ON uc.user_id = u.user_id
     
                                    WHERE ol.licensee_number <900
                                    AND     ol.import_date = (
                                        SELECT MAX(import_date)
                                        FROM on_lcbo_inventory)
      -- and ol.licensee_number =101  -- for test only
                                    order by  CAST(ol.licensee_number AS UNSIGNED), sku
                                    ";
                }

                DataTable dt = _dbConnector.GetDataFromDatabase(false, sqlCommand);
                return dt;
            }
            catch (Exception ex)
            {

                return null;
            }
        }


        public DataTable Get_MB_Items()
        {   
            try
            {
                string sqlCommand = @"
                                    SELECT * from mb_products_details order by listing ASC
                                      
                                    ";

                

                DataTable dt = _dbConnector.GetDataFromDatabase(false, sqlCommand);
                return dt;
            }
            catch (Exception ex)
            {

                return null;
            }
        }


        public DataTable Get_MB_Store_Sales(string import_date = "")
        {
            try
            {
                string sqlCommand = @"
                                    SELECT *
                                        FROM mb_sales
                                        WHERE import_date = (
                                            SELECT MAX(import_date)
                                            FROM mb_sales
                                        );
                                    ";



                DataTable dt = _dbConnector.GetDataFromDatabase(false, sqlCommand);
                return dt;
            }
            catch (Exception ex)
            {

                return null;
            }
        }

        public DataTable Get_Distribution_Products(int province_id =5)
        {

            string sqlCommand = "SELECT * FROM distribution_products where province_id =@province_id ORDER BY display_index";

            

            try
            {
                Dictionary<string, string> parameters = new()
                {
                    { "province_id", province_id.ToString() }
                };

                return _dbConnector.GetDataFromDatabase(
                    false,
                    sqlCommand,
                    parameters);
            }
            catch (Exception ex)
            {
                // Log the exception (example)
                _logger.LogError(ex, "Error retrieving LCBO distribution products.");

                throw; // rethrow instead of returning null
            }
        }

        // 33- mb items no history
        public DateTime Get_Lastest_ReportDate(int report_type = 33)
        {
            try
            {
                // mb items
                string sqlCommand = "SELECT import_date FROM mb_products_details";

                //mbll sales report
                if (report_type == 34) {
                    sqlCommand = "SELECT MAX(import_date) import_date FROM mb_sales";
                }
                else if (report_type == 51)
                {
                    sqlCommand = "SELECT MAX(year_week) import_date FROM ssds_sales_on";
                }

                DataTable dt = _dbConnector.GetDataFromDatabase(false, sqlCommand);

                DateTime importDate = dt.Rows.Count > 0 && dt.Rows[0]["import_date"] != DBNull.Value
                    ? DateTime.Parse(dt.Rows[0]["import_date"].ToString())
                    : DateTime.Parse("2026-01-01");

                return importDate;
            }
            catch (Exception ex)
            {

                return DateTime.Parse("2026-01-01"); ;
            }
        }

        public DateTime Get_Lastest_Distribution_Date(int province_id =5)
        {
            try
            {
                string sqlCommand = "SELECT MAX(import_date) import_date FROM on_lcbo_inventory";
                if(province_id == 3)
                {
                    sqlCommand = "SELECT MAX(import_date) import_date FROM MB_inventory";
                }

                DataTable dt = _dbConnector.GetDataFromDatabase(false, sqlCommand);

                DateTime importDate = dt.Rows.Count > 0 && dt.Rows[0]["import_date"] != DBNull.Value
                    ? DateTime.Parse(dt.Rows[0]["import_date"].ToString())
                    : DateTime.Parse("2026-01-01");

                return importDate;
            }
            catch (Exception ex)
            {

                return DateTime.Parse("2026-01-01"); ;
            }
        }

        public DataTable Get_Lastest_LCBO_Fiscal_Week()
        {
            try
            {
                string sqlCommand = @"
                    SELECT max(year_week) as import_date
                    FROM ssds_sales_on
                    ";

            
                return _dbConnector.GetDataFromDatabase(
                    false,
                    sqlCommand,
                    null);
            }
            catch (Exception ex)
            {
                // Log exception here
                return null;
            }
        }
        //get single lcbo fiscal week by given reportDate
        public DataTable Get_LCBO_Fiscal_Week(DateTime reportDate)
        {
            try
            {
                string sqlCommand = @"
            SELECT *
            FROM on_fiscal
            WHERE @report_date BETWEEN start_date AND end_date";

                Dictionary<string, string> parameters = new()
                {
                    { "report_date", reportDate.ToString("yyyy-MM-dd") }
                };

                return _dbConnector.GetDataFromDatabase(
                    false,
                    sqlCommand,
                    parameters);
            }
            catch (Exception ex)
            {
                // Log exception here
                return null;
            }
        }


        public DataTable Get_LCBO_Report_Weeks(DateTime currentReportDate)
        {
            
            DataTable reportDateInfo = Get_LCBO_Fiscal_Week(currentReportDate);
            string? fiscal_week = reportDateInfo.Rows.Count > 0 ? reportDateInfo.Rows[0]["year_week"].ToString() : "0";

            string fiscalWeekFilter =(int.Parse(fiscal_week) -8).ToString();
            try
            {
                string sqlCommand = @"
                                    SELECT distinct import_date, fiscal_week
                                    FROM on_lcbo_inventory
                                    where fiscal_week > @fiscalWeekFilter
                                    order by fiscal_week desc";

                Dictionary<string, string> parameters = new()
                {
                    { "fiscalWeekFilter", fiscalWeekFilter }
                };

                return _dbConnector.GetDataFromDatabase(
                    false,
                    sqlCommand,
                    parameters);
            }
            catch (Exception ex)
            {
                // Log exception here
                return null;
            }
        }

        public DataTable Get_LCBO_Inventory_Store_Counts(DateTime report_date)
        {
            try
            {
                string sqlCommand_org = @"
                                    SELECT
                                        u.user_id,
                                        u.first_name,
                                        i.sku,
                                        i.product_name,
                                        COUNT(DISTINCT c.customer_id) AS store_count
                                    From users u
                                   INNER JOIN users_customers uc
                                                ON u.user_id = uc.user_id
                                                AND uc.deleted = 0
                                            INNER JOIN customers c
                                                ON uc.customer_id = c.customer_id
                                                AND c.deleted = 0
                                                AND c.lkup_store_type_id = 25
                                            INNER JOIN on_lcbo_inventory i
                                                ON c.licensee_number = i.licensee_number
                                            INNER JOIN distribution_products odp
                                                ON i.sku = odp.sku
                                                and odp.province_id=5
                                            WHERE u.province_id = 5
                                                AND u.deleted = 0
                                                AND u.user_color <> ''
                                                and i.import_date =@report_date
                                            GROUP BY
                                                u.user_id,
                                                u.first_name,
                                                i.sku,
                                                i.product_name
                                            ORDER BY
                                                u.first_name,
                                                i.product_name;
                                    ";
string sqlCommand = @"
                              SELECT
                                    u.user_id,
                                    u.first_name,
                                    i.sku,
                                    i.product_name,
                                    COUNT(DISTINCT c.customer_id) AS store_count,
                                    odp.display_index
                                FROM users u
                                INNER JOIN users_customers uc
                                    ON u.user_id = uc.user_id
                                    AND uc.deleted = 0
                                INNER JOIN customers c
                                    ON uc.customer_id = c.customer_id
                                    AND c.deleted = 0
                                    AND c.lkup_store_type_id = 25
                                INNER JOIN on_lcbo_inventory i
                                    ON c.licensee_number = i.licensee_number
                                INNER JOIN distribution_products odp
                                    ON odp.sku = i.sku
                                    and odp.province_id =5
                                WHERE u.province_id = 5
                                    AND u.deleted = 0
                                    AND u.user_color <> ''
                                    AND i.import_date = '2026-07-26'
                                   
                                GROUP BY
                                    u.user_id,
                                    u.first_name,
                                    i.sku,
                                  
                                    odp.display_index
                                ORDER BY
                                    u.first_name,
                                    odp.display_index;
                                    ";
                Dictionary<string, string> parameters = new()
                {
                    { "import_date", report_date.Date.ToString() },
                   
                };

                DataTable dt = _dbConnector.GetDataFromDatabase(false, sqlCommand, parameters);
              
                return dt;
            }
            catch (Exception ex)
            {

                return null;
            }
        }

        public DataTable Get_LCBO_Inventory_Store_Counts_by_week(string fiscal_week)
        {
            //string fiscal_week_str = fiscal_year.ToString() + fiscal_week.ToString("D2");
            try
            {
                
                string sqlCommand = @"
                              SELECT
                                    u.user_id,
                                    u.first_name,
                                    i.sku,
                                    i.product_name,
                                    COUNT(DISTINCT c.customer_id) AS store_count,
                                    odp.display_index
                                FROM users u
                                INNER JOIN users_customers uc
                                    ON u.user_id = uc.user_id
                                    AND uc.deleted = 0
                                INNER JOIN customers c
                                    ON uc.customer_id = c.customer_id
                                    AND c.deleted = 0
                                    AND c.lkup_store_type_id = 25
                                INNER JOIN on_lcbo_inventory i
                                    ON c.licensee_number = i.licensee_number
                                INNER JOIN distribution_products odp
                                    ON odp.sku = i.sku
                                    and odp.province_id =5
                                WHERE u.province_id = 5
                                    AND u.deleted = 0
                                    AND u.user_color <> ''
                                    AND i.fiscal_week = @fiscal_week
                                   
                                GROUP BY
                                    u.user_id,
                                    u.first_name,
                                    i.sku,
                                  
                                    odp.display_index
                                ORDER BY
                                    u.first_name,
                                    odp.display_index;
                                    ";
                Dictionary<string, string> parameters = new()
                {
                    { "fiscal_week",fiscal_week },

                };

                DataTable dt = _dbConnector.GetDataFromDatabase(false, sqlCommand, parameters);

                return dt;
            }
            catch (Exception ex)
            {

                return null;
            }
        }

        public DataTable Get_Inventory_Report_Weeks(DateTime currentReportDate, int province_id=5)
        {

            DataTable reportDateInfo = null;
            string fiscalWeekFilter = "";
            string inventory_talbe = "on_lcbo_inventory";
            string week_field = "fiscal_week";

            if (province_id == 5)
            {
                reportDateInfo = Get_LCBO_Fiscal_Week(currentReportDate);
                string? fiscal_week = reportDateInfo.Rows.Count > 0 ? reportDateInfo.Rows[0]["year_week"].ToString() : "0";

                 fiscalWeekFilter = (int.Parse(fiscal_week) - 8).ToString();
            }
            else
            {
                
                fiscalWeekFilter = DateTime.Now.ToString("yyyy") + (Convert.ToInt32(CSHelper.GetWeekOfYear(currentReportDate))-8).ToString();
                inventory_talbe = "mb_inventory";
                week_field = "year_week";

            }  
            try
            {
                string sqlCommand = @"
                                    SELECT distinct import_date, year_week
                                    FROM mb_inventory
                                    where year_week > @fiscalWeekFilter
                                    order by year_week desc";
                if (province_id == 5) {
                    sqlCommand = @"
                                    SELECT distinct import_date, fiscal_week
                                    FROM on_lcbo_inventory
                                    where fiscal_week > @fiscalWeekFilter
                                    order by fiscal_week desc";
                }
               

                Dictionary<string, string> parameters = new()
                {
                    { "fiscalWeekFilter", fiscalWeekFilter },
                };

                return _dbConnector.GetDataFromDatabase(
                    false,
                    sqlCommand,
                    parameters);
            }
            catch (Exception ex)
            {
                // Log exception here
                return null;
            }
        }
        public DataTable Get_MBL_Inventory_Store_Counts_by_week(string report_week)
        {
            //string fiscal_week_str = fiscal_year.ToString() + fiscal_week.ToString("D2");
            try
            {

                string sqlCommand = @"
                              SELECT
                                dp.sku,
                                dp.product_name,
                                COUNT(DISTINCT i.licensee_number) AS store_count,
                                dp.display_index
                            FROM distribution_products dp
                            LEFT JOIN mb_inventory i
                                ON dp.sku = i.sku
                                AND i.year_week = @report_week
                            WHERE dp.province_id = 3
                            GROUP BY
                                dp.sku,
                                dp.product_name,
                                dp.display_index
                            ORDER BY
                                dp.display_index;

                                    ";
                Dictionary<string, string> parameters = new()
                {
                    { "report_week",report_week },

                };

                DataTable dt = _dbConnector.GetDataFromDatabase(false, sqlCommand, parameters);

                return dt;
            }
            catch (Exception ex)
            {

                return null;
            }
        }


    }
}
