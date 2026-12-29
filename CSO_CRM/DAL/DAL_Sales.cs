using CSO_CRM.DAL;
using CSO_CRM.Models;
using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using MySqlConnector;
using System.Data;
using System.Reflection.Metadata.Ecma335;
using System.Text;



namespace CSO_CRM.DAL
{
    public class DAL_Sales
    {
        private readonly DBConnector _CSWSGlobalDAL = new DBConnector();

        public void clearSaleTemp()
        {
            // region 1
            string sqlCommand = "";
            sqlCommand = @"TRUNCATE ssds_sales_temp";
            _CSWSGlobalDAL.Exe_SQL(false, sqlCommand, null);

        }

        public void ClearOnlcboSales(string yearWeek)
        {
            string sqlCommand = "DELETE FROM ssds_sales_on WHERE year_week = @year_week";

            Dictionary<string, string> parameters = new()
            {
                { "year_week", yearWeek },
            };

            _CSWSGlobalDAL.Exe_SQL(false, sqlCommand, parameters);
        }

        public void ClearSalesTable(string yearWeek, int report_type)
        {

            string sqlCommand = "DELETE FROM ssds_sales_on WHERE year_week = @year_week";
            if (report_type == 34) {
                sqlCommand = "DELETE FROM mb_sales WHERE year_week = @year_week";
            }

            Dictionary<string, string> parameters = new()
            {
                { "year_week", yearWeek },
            };

            _CSWSGlobalDAL.Exe_SQL(false, sqlCommand, parameters);
        }

        public string GetYearWeekFromTemp()
        {
            string sqlCommand = "SELECT on_sale_date FROM ssds_sales_temp LIMIT 1";

            DBConnector db = new DBConnector();

            object result = db.ExecuteScalar(false, sqlCommand);

            return result != null && result != DBNull.Value
                ? result.ToString()
                : string.Empty;
        }

        public NewCustomerProductResult importONLCBOSalesFromTemp()
        {
            string yearweek = GetYearWeekFromTemp();
            Console.WriteLine($"DEBUG: yearweek from temp = '{yearweek}'");
            ClearOnlcboSales(yearweek);

            try
            {
                string sqlCommand = @" INSERT INTO ssds_sales_on (Licensee_No, 
                            parent_licensee_no,
                            SKUA, unit_sales, product_name, on_sale_date) 
                                VALUES
                            (@license_no, @parent_licensee_no, @sku, @unit_sales, @product_name, @year_week)";

                sqlCommand = @" insert ssds_sales_on (parent_lic,
                            year_week,unit_sales, customer_id,user_id, product_id, when_entered, created_user_id,modified_user_id,Licensee_No, 
                            SKUA, cases_sold, case_value, profit_per_unit, price_per_unit,is_international,product_name,lkup_store_type_id,
                            price_winery,product_type_id,province_id)
			                                    select parent_licensee_no, on_sale_date,unit_sales, IFNULL(c.customer_id, 0), IFNULL(u.user_id, 0), IFNULL(w.wine_id, 0),	  
                            NOW(), 15, 15, t.Licensee_No, t.SKUA, t.unit_sales/w.bottles_per_case, 
1, 0.3,2, 1, 
                            t.product_name, IFNULL(c.lkup_store_type_id, 0),  2 ,  1, 5

                         From ssds_sales_temp t
					    
					    left outer join customers c on t.Licensee_NO = c.licensee_number and c.deleted=0  and c.licensee_number<>0 
                             and c.province_id = 5
					    left outer join users_customers u on u.customer_id = c.customer_id
			            left outer join  wines_info wi ON wi.cspc_code = t.skua
    
                            AND wi.province_id = 5
                            AND wi.deleted = 0
                            LEFT OUTER JOIN
                        wines w ON wi.wine_id = w.wine_id AND w.deleted = 0
                     ";



                _CSWSGlobalDAL.Exe_SQL(false, sqlCommand);

                sqlCommand = @"update ssds_sales_on s, beers b, beers_info bf

                set 
                s.product_id = b.beer_id,
				s.unit_sales = (s.unit_sales * b.bottles_per_pack),
				s.cases_sold = (s.unit_sales * b.bottles_per_pack / b.bottles_per_case),
				s.case_value = (bf.case_value / bf.case_sold),
				s.profit_per_unit = bf.profit_per_unit,
				s.price_winery = bf.price_winery,
				s.price_per_unit = bf.price_per_unit,
				s.product_id = 2

                where s.skua = bf.cspc_code

                and bf.beer_id = b.beer_id

                and bf.province_id =5
                and s.province_id =5
                and s.year_week = @year_week
              ";

                Dictionary<string, string> parameters = new()
            {
                { "year_week", yearweek },

            };

                _CSWSGlobalDAL.Exe_SQL(false, sqlCommand, parameters);

            }
            catch (Exception ex)
            {
                throw;
            }

            // After import and update, collect new customers and new products
            var result = GeNewCustomerAndProducts(yearweek);
            return result;
        }

        public NewCustomerProductResult GeNewCustomerAndProducts(string yearWeek)
        {
            var result = new NewCustomerProductResult();
            Console.WriteLine($"DEBUG: GeNewCustomerAndProducts called with yearWeek = '{yearWeek}'");

            string sqlCommand = @"SELECT distinct Licensee_No
                                  FROM ssds_sales_on
                                  WHERE year_week = '202501'
                                  AND customer_id = 0";
            Dictionary<string, string> parameters = new()
            {
                { "year_week", yearWeek },
            };

            DataTable dtCustomers = _CSWSGlobalDAL.GetDataFromDatabase(false, sqlCommand, parameters);
            Console.WriteLine($"DEBUG: Customers query returned {dtCustomers?.Rows.Count ?? 0} rows");
            if (dtCustomers != null)
            {/*
               

              */
                foreach (DataRow row in dtCustomers.Rows)
                {
                    var val = row["Licensee_No"]?.ToString();
                    if (!string.IsNullOrEmpty(val)) result.NewCustomers.Add(val);
                }
            }

            sqlCommand = @"SELECT distinct CONCAT(SKUA, ', ', product_name) AS newProduct
                           FROM ssds_sales_on
                           WHERE year_week = @year_week
                           AND product_id = 0";

            parameters = new()
            {
                { "year_week", yearWeek },
            };
            DataTable dtProducts = _CSWSGlobalDAL.GetDataFromDatabase(false, sqlCommand, parameters);
            Console.WriteLine($"DEBUG: Products query returned {dtProducts?.Rows.Count ?? 0} rows");
            if (dtProducts != null)
            {
                foreach (DataRow row in dtProducts.Rows)
                {
                    var val = row["newProduct"]?.ToString();
                    if (!string.IsNullOrEmpty(val)) result.NewProducts.Add(val);
                }
            }

            Console.WriteLine($"DEBUG: Result has {result.NewCustomers.Count} customers and {result.NewProducts.Count} products");
            return result;
        }

        public void Insert_To_SalesTemp(ONLCBOData mdSales)
        {
            //MD_Sales mD_Sales = new MD_Sales();
            try
            {
                string sqlCommand = @" INSERT INTO ssds_sales_temp (Licensee_No, 
                            parent_licensee_no,
                            SKUA, unit_sales, product_name, on_sale_date) 
                                VALUES
                            (@license_no, @parent_licensee_no, @sku, @unit_sales, @product_name, @year_week)";

                Dictionary<string, string> parameters = new()
            {
                { "license_no", mdSales.licensee_number },
                 { "parent_licensee_no", mdSales.parent_licensee_number },
                     { "sku", mdSales.SKU },
                    { "unit_sales", mdSales.units_sold.ToString()},
                    { "product_name", mdSales.product_name},
                    { "year_week", mdSales.year_week}
            };

                _CSWSGlobalDAL.Exe_SQL(false, sqlCommand, parameters);

            }
            catch (Exception ex)
            {
                throw;
            }

        }

        public void BulkInsertMBLStoreSales(List<MBLLSales> list)
        {
            if (list == null || list.Count == 0) return;

            DAL_Reports dal_Reports = new DAL_Reports();

            string sqlCommand = @"INSERT INTO mb_sales (
                                import_date,
                                customer_no,
                                customer_name,
                                sku,
                                P1,P2,P3,P4,P5,P6,P7,P8,P9,P10,P11,P12,
                                
                                year_week
                            )
                            VALUES (
                                @import_date,
                                @customer_no,
                                @customer_name,
                                @sku,
                                @P1,@P2,@P3,@P4,@P5,@P6,@P7,@P8,@P9,@P10,@P11,@P12,
                               
                                @year_week
                            );";
            // Use your working DB Connector to get a raw connection
            using (MySqlConnection conn = new DBConnector().GetConnection())
            {
                conn.Open();

                // Start a Transaction. This is the magic key for speed.
                using (MySqlTransaction transaction = conn.BeginTransaction())
                {
                    try
                    {
                        using (MySqlCommand cmd = new MySqlCommand(sqlCommand, conn, transaction))
                        {
                            cmd.Parameters.Add("@import_date", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@customer_no", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@customer_name", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@sku", MySqlDbType.VarChar);

                            // Add p1 - p12
                            for (int i = 1; i <= 12; i++)
                            {
                                cmd.Parameters.Add($"@p{i}", MySqlDbType.VarChar);
                            }

                            cmd.Parameters.Add("@year_week", MySqlDbType.VarChar);

                            foreach (var item in list)
                            {
                                cmd.Parameters["@import_date"].Value = item.import_date ?? (object)DBNull.Value;
                                cmd.Parameters["@sku"].Value = item.sku ?? (object)DBNull.Value;
                                cmd.Parameters["@customer_no"].Value = item.customer_no ?? (object)DBNull.Value;
                                cmd.Parameters["@customer_name"].Value = item.customer_name ?? (object)DBNull.Value;

                                // Set p1 - p12 values
                                for (int i = 1; i <= 12; i++)
                                {
                                    cmd.Parameters[$"@p{i}"].Value = item.p[i-1].ToString();  
                                 }

                                cmd.Parameters["@year_week"].Value = item.year_week ?? (object)DBNull.Value;

                                cmd.ExecuteNonQuery();
                            }
                        }

                        // Commit all 5,000 records to the database at once
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        // If anything crashes, rollback so the database stays clean
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }


    }
}
