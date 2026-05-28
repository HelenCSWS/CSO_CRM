using ClosedXML.Excel;
using CSO_MVC.CSHelpers;
using Microsoft.AspNetCore.Http;
using MySqlConnector;
using System;
using System.Collections.Generic;



namespace CSO_MVC.DAL
{
    public class DAL_Upload_Customers
    {
        private readonly DBConnector _db = new DBConnector();

        public void ClearUploadedCustomers()
        {
            const string sql = "DELETE FROM Uploaded_customers";
            _db.Exe_SQL(false, sql);
        }

        public void SaveUploadCustomers_org(IFormFile file)
        {
            if (file == null || file.Length == 0) return;

            // Clear existing uploaded customers
            ClearUploadedCustomers();

            using (var workbook = new XLWorkbook(file.OpenReadStream()))
            {
                var worksheet = workbook.Worksheet(1);
                var headerRow = worksheet.Row(1);

                // Map column names to indices
                var columnMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (int c = 1; c <= headerRow.LastCellUsed().Address.ColumnNumber; c++)
                {
                    var header = worksheet.Cell(1, c).GetString().Trim();
                    if (!string.IsNullOrEmpty(header) && !columnMap.ContainsKey(header))
                        columnMap[header] = c;
                }

                // Helper to read cell by header name
                string GetCell(int row, string header)
                {
                    if (!columnMap.ContainsKey(header)) return string.Empty;
                    return worksheet.Cell(row, columnMap[header]).GetString().Trim();
                }

                int row = 2;
                while (true)
                {
                    var license = GetCell(row, "Licence Number");
                    if (string.IsNullOrWhiteSpace(license)) break; // assume end of data

                    license = license.Replace("LSL", "");

                    var name = GetCell(row, "Name");
                    var estabType = GetCell(row, "Establishment Type");
                    var address = GetCell(row, "Address");
                    var city = GetCell(row, "City");
                    var province = GetCell(row, "Province");
                    var postal = GetCell(row, "Postal Code");
                    postal = CSHelper.FormatPostalCode(postal);
                    var totalCapacity = GetCell(row, "Total Capacity");
                    var indoors = GetCell(row, "Indoors");
                    var outdoors = GetCell(row, "Outdoors");

                    // Map to Uploaded_customers columns
                    var parameters = new Dictionary<string, string>()
                    {
                        { "license_number", license },
                        { "customer_name", name },
                        { "address", address },
                        { "po_box", string.Empty },
                        { "city", city },
                        { "postalcode", postal },
                        { "phone", string.Empty },
                        { "total_seats", string.IsNullOrEmpty(indoors) ? "0" : indoors },
                        { "estab_type", estabType },
                        { "fax", string.Empty },
                        { "contact_name", string.Empty },
                        { "contact_name_2", string.Empty },
                        { "province", "5" },
                        { "store_type_id", "27" }
                    };

                    const string insertSql = @"INSERT INTO Uploaded_customers
(license_number, customer_name, address, po_box, city, postalcode, phone, total_seats, estab_type, fax, contact_name, contact_name_2, province, store_type_id)
VALUES
(@license_number, @customer_name, @address, @po_box, @city, @postalcode, @phone, @total_seats, @estab_type, @fax, @contact_name, @contact_name_2, @province, @store_type_id)";

                    try
                    {
                        _db.Exe_SQL(false, insertSql, parameters);
                    }
                    catch (Exception ex)
                    {
                        // Log and continue with next row
                        Console.WriteLine("Error inserting uploaded customer row: " + ex.Message);
                    }

                    row++;
                }
            }
        }

        public void SaveUploadCustomers(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return;

            ClearUploadedCustomers();

            const int batchSize = 500;

            using (var workbook = new XLWorkbook(file.OpenReadStream()))
            {
                var worksheet = workbook.Worksheet(1);
                var headerRow = worksheet.Row(1);

                // Map column names
                var columnMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                for (int c = 1; c <= headerRow.LastCellUsed().Address.ColumnNumber; c++)
                {
                    var header = worksheet.Cell(1, c).GetString().Trim();

                    if (!string.IsNullOrEmpty(header) && !columnMap.ContainsKey(header))
                    {
                        columnMap[header] = c;
                    }
                }

                string GetCell(int row, string header)
                {
                    if (!columnMap.ContainsKey(header))
                        return string.Empty;

                    return worksheet.Cell(row, columnMap[header]).GetString().Trim();
                }
                DBConnector dBConnector = new DBConnector();
                using (var conn = new MySqlConnection(dBConnector.getConnectionString()))
                {
                    conn.Open();

                    using (var tran = conn.BeginTransaction())
                    {
                        try
                        {
                            int row = 2;

                            while (true)
                            {
                                var valueList = new List<string>();
                                var command = conn.CreateCommand();

                                command.Transaction = tran;

                                int batchCount = 0;

                                while (batchCount < batchSize)
                                {
                                    var license = GetCell(row, "Licence Number");

                                    if (string.IsNullOrWhiteSpace(license))
                                        break;

                                    license = license.Replace("LSL", "").Trim();

                                    var name = GetCell(row, "Name");
                                    var estabType = GetCell(row, "Establishment Type");
                                    var address = GetCell(row, "Address");
                                    var city = GetCell(row, "City");
                                    var province = "5";

                                    var postal = CSHelper.FormatPostalCode(
                                        GetCell(row, "Postal Code")
                                    );

                                    var indoors = GetCell(row, "Indoors");

                                    int totalSeats = 0;
                                    int.TryParse(indoors, out totalSeats);

                                    string suffix = batchCount.ToString();

                                    valueList.Add($@"
(
    @license_number{suffix},
    @customer_name{suffix},
    @address{suffix},
    @po_box{suffix},
    @city{suffix},
    @postalcode{suffix},
    @phone{suffix},
    @total_seats{suffix},
    @estab_type{suffix},
    @fax{suffix},
    @contact_name{suffix},
    @contact_name_2{suffix},
    @province{suffix},
    @store_type_id{suffix}
)");

                                    command.Parameters.AddWithValue($"@license_number{suffix}", license);
                                    command.Parameters.AddWithValue($"@customer_name{suffix}", name);
                                    command.Parameters.AddWithValue($"@address{suffix}", address);
                                    command.Parameters.AddWithValue($"@po_box{suffix}", "");
                                    command.Parameters.AddWithValue($"@city{suffix}", city);
                                    command.Parameters.AddWithValue($"@postalcode{suffix}", postal);
                                    command.Parameters.AddWithValue($"@phone{suffix}", "");
                                    command.Parameters.AddWithValue($"@total_seats{suffix}", totalSeats);
                                    command.Parameters.AddWithValue($"@estab_type{suffix}", estabType);
                                    command.Parameters.AddWithValue($"@fax{suffix}", "");
                                    command.Parameters.AddWithValue($"@contact_name{suffix}", "");
                                    command.Parameters.AddWithValue($"@contact_name_2{suffix}", "");
                                    command.Parameters.AddWithValue($"@province{suffix}", province);
                                    command.Parameters.AddWithValue($"@store_type_id{suffix}", 27);

                                    batchCount++;
                                    row++;
                                }

                                if (valueList.Count == 0)
                                    break;

                                command.CommandText = $@"
INSERT INTO uploaded_customers
(
    license_number,
    customer_name,
    address,
    po_box,
    city,
    postalcode,
    phone,
    total_seats,
    estab_type,
    fax,
    contact_name,
    contact_name_2,
    province,
    store_type_id
)
VALUES
{string.Join(",", valueList)}
";

                                command.ExecuteNonQuery();

                                // End of file
                                if (batchCount < batchSize)
                                    break;
                            }

                            tran.Commit();
                        }
                        catch
                        {
                            tran.Rollback();
                            throw;
                        }
                    }
                }
            }
        }

        // 1. Update existing customers from Uploaded_customers
        public void UpdateExistONCustomers()
        {
            var sql = @"UPDATE customers c
JOIN Uploaded_customers uc ON c.licensee_number = uc.license_number AND c.lkup_store_type_id = uc.store_type_id
SET c.province_id = 5,
    c.customer_name = uc.customer_name,
    c.billing_address_street = uc.address,
    c.billing_address_city = uc.city,
    c.billing_address_postalcode = uc.postalcode,
    c.total_seats = CAST(uc.total_seats AS SIGNED),
    c.po_box = uc.po_box,
    c.lkup_store_type_id = 27,
    c.sub_type = uc.estab_type,
    c.status = 0,
    c.deleted = 0
WHERE c.province_id = 5 AND c.lkup_store_type_id = uc.store_type_id AND c.licensee_number = uc.license_number";

            _db.Exe_SQL(false, sql);
        }

        // 2. Mark out-of-band customers (not in uploaded list) as status = 1
        public void UpdateOOBCustomers()
        {
            var sql = @"UPDATE customers c
LEFT JOIN Uploaded_customers uc ON c.licensee_number = uc.license_number
SET c.status = 1
WHERE uc.license_number IS NULL
  AND c.province_id = 5
  AND c.lkup_store_type_id = 27
   AND c.deleted = 0";

            _db.Exe_SQL(false, sql);
        }

        // 3. Add new customers found in Uploaded_customers but not in customers
        // Returns a DataTable of the new customers inserted (before insert)
        public System.Data.DataTable AddNewOnCustomers()
        {
            var selectSql = @"SELECT uc.license_number, uc.customer_name, uc.address, uc.city, uc.postalcode 
FROM Uploaded_customers uc
WHERE NOT EXISTS (SELECT 1 FROM customers c WHERE c.licensee_number = uc.license_number AND c.province_id = 5 AND c.lkup_store_type_id = 27 and c.deleted = 0)";

            var dtNew = _db.GetDataFromDatabase(false, selectSql, null);

            if (dtNew != null && dtNew.Rows.Count > 0)
            {
                // Insert the new rows into customers
                var insertSql = @"INSERT INTO customers (province_id, customer_name, licensee_number, billing_address_street, billing_address_city, billing_address_postalcode, total_seats, po_box, lkup_store_type_id, sub_type, status, deleted)
SELECT 5,
       uc.customer_name,
       uc.license_number,
       uc.address,
       uc.city,
       uc.postalcode,
 uc.total_seats,
       uc.po_box,
       27,
       uc.estab_type,
       0,
       0
FROM Uploaded_customers uc
WHERE NOT EXISTS (SELECT 1 FROM customers c WHERE c.licensee_number = uc.license_number AND c.province_id = 5 AND c.lkup_store_type_id = 27 AND c.deleted = 0)";

                _db.Exe_SQL(false, insertSql);
            }

            return dtNew;
        }
    }
}
