using MySqlConnector;
using CSO_MVC.Models;
using System;
using System.Collections.Generic;

namespace CSO_MVC.DAL
{
    public class DAL_Reports
    {
        private readonly DBConnector _dbConnector = new DBConnector();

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
    }
}
