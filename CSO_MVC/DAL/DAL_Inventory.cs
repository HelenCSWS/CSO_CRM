using CSO_MVC.BAL;
using CSO_MVC.DAL;
using CSO_MVC.Models;
using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using MySqlConnector;
using System.Data;
using System.Reflection.Metadata.Ecma335;
using System.Text;


namespace CSO_MVC.DAL
{
    public class DAL_Inventory
    {
        private readonly DBConnector _CSWSGlobalDAL = new DBConnector();

        public void clearInventory_ORG(string importdate, int province_id,string year_week)
        {
            // yyyy-mm-dd
            string import_date = $"{importdate.Substring(0, 4)}-{importdate.Substring(4, 2)}-{importdate.Substring(6, 2)}";

            
            if (province_id == 3)
            {

            }
            string sqlCommand = "DELETE FROM on_lcbo_inventory WHERE import_date = @import_date";

            Dictionary<string, string> parameters = new()
            {
                { "import_date", import_date },
            };

            _CSWSGlobalDAL.Exe_SQL(false, sqlCommand, parameters);

        }

        public void clearInventory(string year_week, int province_id)
        {
            // yyyy-mm-dd ON
            string sqlCommand = "DELETE FROM on_lcbo_inventory WHERE fical_week = @year_week";

            if (province_id == 3) // MB
            {
                sqlCommand = "DELETE FROM mb_inventory WHERE year_week = @year_week";
            }
            

            Dictionary<string, string> parameters = new()
            {
                { "year_week", year_week},
            };

            _CSWSGlobalDAL.Exe_SQL(false, sqlCommand, parameters);

        }

        public void Insert_lcbo_inventory(LCBOInventoryData mdData)
        {
            //MD_Sales mD_Sales = new MD_Sales();
            DAL_Reports dal_Reports = new DAL_Reports();
            DataTable reportDateInfo = dal_Reports.Get_LCBO_Fiscal_Week(Convert.ToDateTime(mdData.import_date));
            string? reportWeek = reportDateInfo.Rows.Count > 0 ? reportDateInfo.Rows[0]["year_week"].ToString() : "";

            try
            {
                string sqlCommand = @" INSERT INTO on_lcbo_inventory (
                            import_date, 
                            sku,  product_name, licensee_number,
                            listing_status,
                            bottle_on_hand, 
                            fiscal_week) VALUES
                            (@import_date,  @sku, @product_name, @licensee_number, @listing_status, @bottle_on_hand, @fiscal_week )";

                Dictionary<string, string> parameters = new()
                {
                    { "import_date", mdData.import_date },
                    { "sku", mdData.sku },
                    { "product_name", mdData.product_name },
                    { "licensee_number", mdData.licensee_number },
                    { "listing_status", mdData.listing_status },
                    { "bottle_on_hand", mdData.qty_on_hand.ToString()},
                    { "fiscal_week", reportWeek }
                };

                _CSWSGlobalDAL.Exe_SQL(false, sqlCommand, parameters);

            }
            catch (Exception ex)
            {
                throw;
            }

        }

        public string Get_LCBO_FiscalWeek(string import_date)
        {
            DAL_Reports dal_Reports = new DAL_Reports();
            DateTime reportDate = DateTime.ParseExact(
                                                 import_date, "yyyyMMdd",
                                                 System.Globalization.CultureInfo.InvariantCulture);

            DataTable reportDateInfo = dal_Reports.Get_LCBO_Fiscal_Week(reportDate);
            string? fiscal_week = reportDateInfo.Rows.Count > 0 ? reportDateInfo.Rows[0]["year_week"].ToString() : "";

            return fiscal_week;
        }

        public void BulkInsertLCBOInventory(List<LCBOInventoryData> list, string import_date)
        {
            if (list == null || list.Count == 0) return;

            DAL_Reports dal_Reports = new DAL_Reports();

            string fiscal_week=Get_LCBO_FiscalWeek(import_date);

            string sqlCommand = @"INSERT INTO on_lcbo_inventory (
                            import_date,                                                     
                            sku, product_name, licensee_number,                        
                            listing_status,                        
                            bottle_on_hand,
                            fiscal_week)                             
                            VALUES                        
                            (@import_date, @sku, @product_name, @licensee_number, @listing_status, @bottle_on_hand, @fiscal_week)";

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
                            // Pre-create parameters to optimize memory allocation
                            cmd.Parameters.Add("@import_date", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@sku", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@product_name", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@licensee_number", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@listing_status", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@bottle_on_hand", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@fiscal_week", MySqlDbType.VarChar);

                            foreach (var item in list)
                            {
                                // Bind values for the current row
                                cmd.Parameters["@import_date"].Value = item.import_date ?? (object)DBNull.Value;
                                cmd.Parameters["@sku"].Value = item.sku ?? (object)DBNull.Value;
                                cmd.Parameters["@product_name"].Value = item.product_name ?? (object)DBNull.Value;
                                cmd.Parameters["@licensee_number"].Value = item.licensee_number ?? (object)DBNull.Value;
                                cmd.Parameters["@listing_status"].Value = item.listing_status ?? (object)DBNull.Value;
                                cmd.Parameters["@bottle_on_hand"].Value = item.qty_on_hand.ToString();
                                cmd.Parameters["@fiscal_week"].Value = fiscal_week;

                                // Executes to the transaction stream instantly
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
        public void BulkInsertMBLInventory(List<MBInventoryData> list)
        {
            if (list == null || list.Count == 0) return;

            DAL_Reports dal_Reports = new DAL_Reports();

            //string sqlCommand = @"INSERT INTO mb_inventory (
            //                import_date,                                                     
            //                sku, product_name, 
            //                licensee_number,                        
            //                case_on_hand,                        
            //                bottle_on_hand,
            //                year_week)                             
            //                VALUES                        
            //                (@import_date, @sku, @product_name, @licensee_number, @case_on_hand, @bottle_on_hand, @year_week)";
                            //string sqlCommand = @"INSERT INTO mb_inventory (
                            //                        import_date,
                            //                        sku,
                            //                        product_name,
                            //                        licensee_number,
                            //                        case_on_hand,
                            //                        bottle_on_hand,
                            //                        year_week
                            //                    )
                            //                    SELECT
                            //                        @import_date,
                            //                        @sku,
                            //                        p.product_name,
                            //                        @licensee_number,
                            //                        @case_on_hand,
                            //                        @bottle_on_hand,
                            //                        @year_week
                            //                    FROM distribution_products p
                            //                    WHERE p.sku = @sku
                            //                    and p.province_id =3";
                                              string sqlCommand = @"INSERT INTO mb_inventory (
                                                import_date,
                                                sku,
                                                product_name,
                                                licensee_number,
                                                case_on_hand,
                                                bottle_on_hand,
                                                year_week
                                            )
                                            VALUES (
                                                @import_date,
                                                @sku,
                                                COALESCE(
                                                    (SELECT product_name
                                                     FROM distribution_products p
                                                     WHERE sku = @sku
                                                        and p.province_id=3),
                                                    ''
                                                ),
                                                @licensee_number,
                                                @case_on_hand,
                                                @bottle_on_hand,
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
                            // Pre-create parameters to optimize memory allocation
                            cmd.Parameters.Add("@import_date", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@sku", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@product_name", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@licensee_number", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@case_on_hand", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@bottle_on_hand", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@year_week", MySqlDbType.VarChar);

                            foreach (var item in list)
                            {
                                // Bind values for the current row
                                cmd.Parameters["@import_date"].Value = item.import_date ?? (object)DBNull.Value;
                                cmd.Parameters["@sku"].Value = item.sku ?? (object)DBNull.Value;
                                cmd.Parameters["@product_name"].Value = item.product_name ?? (object)DBNull.Value;
                                cmd.Parameters["@licensee_number"].Value = item.licensee_number ?? (object)DBNull.Value;
                                cmd.Parameters["@case_on_hand"].Value = item.onhand_cases.ToString() ?? (object)DBNull.Value;
                                cmd.Parameters["@bottle_on_hand"].Value = item.onhand_bottles.ToString();
                                cmd.Parameters["@year_week"].Value = item.year_week;

                                // Executes to the transaction stream instantly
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

