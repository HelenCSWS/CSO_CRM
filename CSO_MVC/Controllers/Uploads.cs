using ClosedXML.Excel;
using CSO_MVC.BAL;
using CSO_MVC.CSHelpers;
using CSO_MVC.DAL;
using CSO_MVC.Models;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Net.NetworkInformation;
using System.Text;




namespace CSO_MVC.Controllers
{
    public class Uploads : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult ONSales()
        {
            return View();
        }

        public IActionResult ONSalesDownload()
        {
            return View();
        }

        public IActionResult UploadLCBOInventory()
        {
            DAL_Reports dalReports = new DAL_Reports();

            DateTime lastDate = dalReports.Get_Lastest_Distribution_Date();
            ViewBag.ImportDate = lastDate.ToString("yyyy-MM-dd");

            DataTable reportDateInfo = dalReports.Get_LCBO_Fiscal_Week(lastDate);
            ViewBag.reportWeek = reportDateInfo.Rows.Count > 0 ? reportDateInfo.Rows[0]["week"].ToString() : "";

           // = dalReports.Get_LCBO_Fiscal_Week(lastDate);


            return View();
        }

        public IActionResult UploadMBLInventory()
        {
            DAL_Reports dalReports = new DAL_Reports();

            DateTime lastDate = dalReports.Get_Lastest_Distribution_Date(3);

            ViewBag.reportWeek=CSHelper.GetWeekOfYear(DateTime.Today).ToString();
            ViewBag.ImportDate = lastDate.ToString("yyyy-MM-dd");



            return View();
        }

        public IActionResult UploadMBItems()
        {
            DAL_Reports dalReports = new DAL_Reports();

   
            DateTime lastDate = dalReports.Get_Lastest_ReportDate(33);
            ViewBag.ImportDate = lastDate.ToString("yyyy-MM-dd");


            return View();
        }


        public async Task<byte[]?> DownloadLcboFile()

        {
            try
            {
                string f_year = Request.Form["lcbo_fiscal_year"].ToString() ?? string.Empty;
                string f_week = Request.Form["lcbo_fiscal_week"].ToString() ?? string.Empty;

                f_week = int.Parse(f_week).ToString("D2");


                // URL with space encoded to %20 to avoid breakages
                //  string url = @"https://sod.lcbo.com/api/download/Option%207b%20and%20Licensee%20Lookup%202025/allw027b.zip";


                string url = "https://sod.lcbo.com/api/download/Option%207b%20and%20Licensee%20Lookup%20" + f_year.ToString() + "/allw" + f_week.ToString() + "7b.zip";

                using (var client = new HttpClient())
                {
                    string auth = Convert.ToBase64String(Encoding.ASCII.GetBytes("XTCSW:ONCS3"));
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", auth);

                    var response = await client.GetAsync(url);

                    if (!response.IsSuccessStatusCode)
                        return null;

                    return await response.Content.ReadAsByteArrayAsync();
                }
            }
            catch (Exception ex)
            {
                // Log ex.Message here
                Console.WriteLine(ex.Message);
                return null;
            }
        }

        [HttpPost]
        public async Task<IActionResult> DownloadLCBOSalesFromWeb()
        {
            // 1. Await the downloaded file bytes
//            byte[]? fileBytes = await DownloadLcboFile();
            string f_year = Request.Form["lcbo_fiscal_year"].ToString() ?? string.Empty;
            string f_week = Request.Form["lcbo_fiscal_week"].ToString() ?? string.Empty;

            byte[]? fileBytes = await CSHelper.DownloadWebFileByLink(1, f_year, f_week);

            if (fileBytes == null || fileBytes.Length == 0)
            {
                return BadRequest(new { error = "Failed to download the data file from LCBO web service." });
            }

            Stream? datFileStream = null;

            try
            {
                // 2. Open the downloaded bytes into a MemoryStream representing the Zip
                using (var zipStream = new MemoryStream(fileBytes))
                using (var zipArchive = new ZipArchive(zipStream, ZipArchiveMode.Read))
                {
                    // Find .dat file in the zip
                    var datEntry = zipArchive.Entries.FirstOrDefault(e => e.Name.EndsWith(".dat", StringComparison.OrdinalIgnoreCase));

                    if (datEntry == null)
                    {
                        return BadRequest(new { error = "The downloaded ZIP archive does not contain a valid .dat file." });
                    }

                    // Extract .dat file to memory stream
                    datFileStream = new MemoryStream();
                    using (var entryStream = datEntry.Open())
                    {
                        entryStream.CopyTo(datFileStream);
                        datFileStream.Position = 0;
                    }
                }

                // 3. Parse the .dat file
                var parsedRows = new List<ONLCBOData>();

                using (var reader = new StreamReader(datFileStream))
                {
                    string? line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Length < 89) continue;

                        string currentAgentCode = line.Substring(55, 4).Trim();

                        // Validate currentAgentCode is numeric
                        if (!int.TryParse(currentAgentCode, out _))
                        {
                            return BadRequest(new { error = "Invalid data format inside the .dat file." });
                        }

                        if (currentAgentCode == "1019")
                        {
                            try
                            {
                                var record = new ONLCBOData
                                {
                                    licensee_number = line.Substring(0, 8).TrimStart('0'),
                                    SKU = line.Substring(8, 7).TrimStart('0'),
                                    product_name = line.Substring(15, 17).Trim(),
                                    SetSubsetCode = line.Substring(32, 6),
                                    SetSubsetName = line.Substring(38, 17).Trim(),
                                    AgentCode = int.Parse(currentAgentCode),
                                    AgentName = line.Substring(59, 13).Trim(),
                                    units_sold = int.Parse(line.Substring(72, 7)),
                                    parent_licensee_number = line.Substring(79, 4),
                                    year_week = line.Substring(83, 6)
                                };

                                parsedRows.Add(record);
                            }
                            catch
                            {
                                return BadRequest(new { error = "Error parsing line item metrics." });
                            }
                        }
                    }
                }

                // 4. If validation passed and we have parsed rows, insert to temp and import
                if (parsedRows.Count > 0)
                {
                    DAL_Sales dal = new DAL_Sales();
                    dal.clearSaleTemp(); // clear temp table before inserting new data

                    foreach (var r in parsedRows)
                    {
                        dal.Insert_To_SalesTemp(r);
                    }

                    var newItems = dal.importONLCBOSalesFromTemp();

                    return Json(new { newItems = newItems });
                }
                else
                {
                    return BadRequest(new { error = "No matching agent records found in the file." });
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = $"An error occurred during processing: {ex.Message}" });
            }
            finally
            {
                datFileStream?.Dispose();
            }
        }

        public IActionResult ONCustomers()
        {
            return View();
        }

       
        [HttpPost]
        public IActionResult UploadONCusotmers(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest(new { error = "Please upload a correct customers Excel file." });

            try
            {
                var dal = new DAL_Upload_Customers();

                // Save uploaded rows into Uploaded_customers
                dal.SaveUploadCustomers(file);

                // Update existing customers and mark OOB
                dal.UpdateExistingONCustomers();
                dal.UpdateOOBCustomers();

                // Add new customers and get the new rows
                var dtNew = dal.AddNewOnCustomers();

                if (dtNew != null && dtNew.Rows.Count > 0)
                {
                    using (var workbook = new XLWorkbook())
                    {
                        var ws = workbook.Worksheets.Add("NewCustomers");
                        // write headers
                        for (int c = 0; c < dtNew.Columns.Count; c++)
                        {
                            ws.Cell(1, c + 1).Value = dtNew.Columns[c].ColumnName;
                        }

                        // write rows
                        for (int r = 0; r < dtNew.Rows.Count; r++)
                        {
                            for (int c = 0; c < dtNew.Columns.Count; c++)
                            {
                                ws.Cell(r + 2, c + 1).Value = dtNew.Rows[r][c]?.ToString() ?? string.Empty;
                            }
                        }

                        ws.Columns().AdjustToContents();
                        using (var ms = new MemoryStream())
                        {
                            workbook.SaveAs(ms);
                            var bytes = ms.ToArray();
                            // Return file directly so browser can download
                            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "New_Customers.xlsx");
                        }
                    }
                }
                else
                {
                    // No new customers - return JSON message to inform the user
                    return Json(new { success = true, message = "There is no new customers" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: /Uploads/UploadFile
        [HttpPost]
        public IActionResult UploadFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("No valid file detected.");
            }

            var fileName = file.FileName;
            var bytes = file.Length;

            // Generate user-friendly size notation
            string fileSize = bytes < 1024 * 1024
                ? $"{((double)bytes / 1024):N2} KB"
                : $"{((double)bytes / (1024 * 1024)):N2} MB";

            // Reply back to JS request with the details
            return Json(new
            {
                fileName = fileName,
                fileSize = fileSize
            });
        }

        [HttpPost]
        public IActionResult UploadLDBOInventory(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("No valid file detected.");
            }
            var fileName = file.FileName;

            Stream? datFileStream = null;
            string? datFileName = null;

            try
            {
                // Check file extension - must be .dat or .zip
                bool isZip = file.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
                bool isDat = file.FileName.EndsWith(".dat", StringComparison.OrdinalIgnoreCase);

                if (!isZip && !isDat)
                {
                    return BadRequest("Please upload a correct .dat file.");
                }

                if (isZip)
                {
                    // Handle zip file
                    using (var zipArchive = new ZipArchive(file.OpenReadStream(), ZipArchiveMode.Read))
                    {
                        // Find .dat file in the zip
                        var datEntry = zipArchive.Entries.FirstOrDefault(e => e.Name.EndsWith(".dat", StringComparison.OrdinalIgnoreCase));

                        if (datEntry == null)
                        {
                            return BadRequest("Please upload a correct .dat file.");
                        }

                        // Extract .dat file to memory stream
                        datFileStream = new MemoryStream();
                        using (var entryStream = datEntry.Open())
                        {
                            entryStream.CopyTo(datFileStream);
                            datFileStream.Position = 0;
                        }
                        datFileName = datEntry.Name;
                    }
                }
                else if (isDat)
                {
                    // Direct .dat file
                    datFileStream = new MemoryStream();
                    file.OpenReadStream().CopyTo(datFileStream);
                    datFileStream.Position = 0;
                    datFileName = file.FileName;
                }

                // Parse the .dat file
                var parsedRows = new List<LCBOInventoryData>();
                string importDate = "";
                using (var reader = new StreamReader(datFileStream))
                {

                    string? line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Length < 47) continue;


                        // Try parse numeric fields safely
                        try
                        {
                            if (importDate == "")
                            {
                                importDate = line.Substring(0, 8);

                            }
                            LCBOInventoryData record = new LCBOInventoryData
                            {
                                import_date = importDate,
                                sku = line.Substring(8, 7).TrimStart('0'),
                                product_name = line.Substring(15, 17).Trim(),
                                licensee_number = line.Substring(32, 4).TrimStart('0'),
                                listing_status = line.Substring(36, 1).Trim(),
                                qty_on_hand = int.Parse(line.Substring(37, 10))
                            };

                            parsedRows.Add(record);


                        }
                        catch
                        {
                            return BadRequest("Please upload a correct .dat file.");
                        }


                    }

                    if (parsedRows.Count > 0)
                    {
                        DAL_Inventory dal = new DAL_Inventory();
                        string fiscalweek = dal.Get_LCBO_FiscalWeek(importDate);
                        dal.clearInventory(fiscalweek, 5); // clear temp table before inserting new data

                        dal.BulkInsertLCBOInventory(parsedRows, importDate);
                    }
                    else
                    {
                        // No valid parsed rows
                        return BadRequest("Please upload a correct .dat file.");
                    }
                }


                DateTime lastDate = DateTime.ParseExact(importDate, "yyyyMMdd", null);

                string formattedDate = lastDate.ToString("yyyy-MM-dd");

                return Json(new
                {
                    success = true,
                    import_date = formattedDate
                });


            }
            catch (Exception ex)
            {
                return BadRequest("Error processing the file: " + ex.Message);
            }
            finally
            {
                datFileStream?.Dispose();
            }
        }

    
        [HttpPost]
        public IActionResult UploadONSales(IFormFileCollection files)
        {
            try
            {
                // Log request details
                Console.WriteLine($"[UploadONSales] Received request with {files?.Count ?? 0} files");

                if (files == null || files.Count == 0)
                {
                    Console.WriteLine("[UploadONSales] No files received");
                    return BadRequest(new { error = "Please upload a correct .dat file." });
                }

                // Enforce max 5 files
                if (files.Count > 5)
                {
                    Console.WriteLine($"[UploadONSales] Too many files: {files.Count} > 5");
                    return BadRequest(new { error = "Maximum 5 files allowed." });
                }

                // Log each file
                foreach (var f in files)
                {
                    Console.WriteLine($"[UploadONSales] File: {f.FileName}, Size: {f.Length} bytes");
                }

                // Aggregate results from all files
                var allNewCustomers = new List<string>();
                var allNewProducts = new List<string>();
                var fileErrors = new List<string>();

            foreach (var file in files)
            {
                if (file.Length == 0)
                {
                    Console.WriteLine($"[UploadONSales] File {file.FileName} is empty");
                    fileErrors.Add($"{file.FileName}: File is empty.");
                    continue;
                }

                Console.WriteLine($"[UploadONSales] Processing file: {file.FileName}");

                // Process each file
                var result = ProcessSingleFile(file);

                // If there was an error, record it
                if (result.Error != null)
                {
                    Console.WriteLine($"[UploadONSales] Error processing {file.FileName}: {result.Error}");
                    fileErrors.Add($"{file.FileName}: {result.Error}");
                    continue;
                }

                Console.WriteLine($"[UploadONSales] Successfully processed {file.FileName}");

                // Aggregate successful results
                if (result.NewItems != null)
                {
                    allNewCustomers.AddRange(result.NewItems.NewCustomers);
                    allNewProducts.AddRange(result.NewItems.NewProducts);
                }
            }

            // Return aggregated results
            if (allNewCustomers.Count == 0 && allNewProducts.Count == 0)
            {
                if (fileErrors.Count > 0)
                {
                    // All files had errors
                    return BadRequest(new { error = string.Join(" | ", fileErrors) });
                }
                // No errors but no new items either
                return Json(new { success = true, message = "Upload success. Upload the new data." });
            }

            // Return aggregated new items
            return Json(new 
            { 
                newItems = new 
                { 
                    NewCustomers = allNewCustomers,
                    NewProducts = allNewProducts
                },
                fileErrors = fileErrors.Count > 0 ? fileErrors : null
            });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UploadONSales] Exception: {ex.Message}");
                Console.WriteLine($"[UploadONSales] Stack Trace: {ex.StackTrace}");
                return BadRequest(new { error = $"Upload failed: {ex.Message}" });
            }
        }


        [HttpPost]
        public IActionResult UploadMBItems(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("No valid file detected.");
            }
            var fileName = file.FileName;

            Stream? datFileStream = null;
            string? datFileName = null;

            try
            {
                // Check file extension - must be .dat or .zip
            
                bool isDat = file.FileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase);

                if (!isDat)
                {
                    return BadRequest("Please upload a correct .txt file.");
                }

                if (isDat)
                {
                    // Direct .dat file
                    datFileStream = new MemoryStream();
                    file.OpenReadStream().CopyTo(datFileStream);
                    datFileStream.Position = 0;
                    datFileName = file.FileName;
                }

                // Parse the .dat file
                var parsedRows = new List<MBItems>();

                using (var reader = new StreamReader(datFileStream))
                {
                    string? line;
                    int lineNumber = 0;

                    string agent_number = "";
                    while ((line = reader.ReadLine()) != null)
                    {
                        lineNumber++;

                        // Skip empty lines
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        string[] columns = line.Split(',');

                        if (columns.Length != 34)
                        {
                            return BadRequest(
                                $"Invalid file format. Line {lineNumber} contains {columns.Length} columns. Expected exactly 34 columns.");
                        }

                        if (agent_number == "")
                        {
                            agent_number = CSHelper.GetStringFromTxt(columns, 0);
                            if (agent_number != "74717")
                            {
                                return BadRequest($"Invalid file.");
                            }
                        }

                        // skip status: D and T
                        string sStatus = CSHelper.GetStringFromTxt(columns, 2).Trim('"');

                        if (sStatus =="D"||sStatus =="T")
                            continue;


                        try
                        {
                            MBItems record = new MBItems
                            {// start from 0
                                sku = CSHelper.GetStringFromTxt(columns, 1),
                                status = CSHelper.GetStringFromTxt(columns, 2).Trim('"'),
                                listing = CSHelper.GetIntFromTxt(columns, 4),
                                bottle_size = CSHelper.GetStringFromTxt(columns, 5),
                                retail_price = CSHelper.GetDecimalFromTxt(columns, 6),
                                product_name = CSHelper.GetStringFromTxt(columns, 11).Trim('"'),
                                ava_cases = CSHelper.GetIntFromTxt(columns, 16),
                                ava_bottles = CSHelper.GetIntFromTxt(columns, 17),
                                cases_allocation = CSHelper.GetIntFromTxt(columns, 19),
                                units_allocation = CSHelper.GetIntFromTxt(columns, 20),
                                po_number = CSHelper.GetStringFromTxt(columns, 24),
                                po_due = CSHelper.GetStringFromTxt(columns, 25).Trim('"'),
                                po_total = CSHelper.GetIntFromTxt(columns, 26),
                                total_on_order = CSHelper.GetIntFromTxt(columns, 33)
                            };

                            parsedRows.Add(record);
                        }
                        catch (Exception ex)
                        {
                            return BadRequest($"Error parsing line {lineNumber}: {ex.Message}");
                        }
                    }

                    if (parsedRows.Count == 0)
                    {
                        return BadRequest("The file does not contain any valid data.");
                    }

                    if (parsedRows.Count > 0)
                    {
                        DAL_Inventory dal = new DAL_Inventory();
                        //string ficalweek = 
                        dal.clearItemsTable(); // truncate mb items table

                        dal.BulkInsertItems(parsedRows);
                    }
                    else
                    {
                        // No valid parsed rows
                        return BadRequest("No valid parsed rows");
                    }
                }
                return Json(new
                {
                    success = true,
                });
            }
            catch (Exception ex)
            {
                return BadRequest("Error processing the file: " + ex.Message);
            }
            finally
            {
                datFileStream?.Dispose();
            }
        }


        [HttpPost]
        public IActionResult UploadMBLInventory(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("No valid file detected.");
            }
            var fileName = file.FileName;

            Stream? datFileStream = null;
            string? datFileName = null;

            try
            {
                // Check file extension - must be .dat or .zip

                bool isDat = file.FileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase);

                if (!isDat)
                {
                    return BadRequest("Please upload a correct .txt file.");
                }

                if (isDat)
                {
                    // Direct .dat file
                    datFileStream = new MemoryStream();
                    file.OpenReadStream().CopyTo(datFileStream);
                    datFileStream.Position = 0;
                    datFileName = file.FileName;
                }

                // Parse the .dat file
                var parsedRows = new List<MBInventoryData>();

                using (var reader = new StreamReader(datFileStream))
                {
                    string? line;
                    int lineNumber = 0;
                    string agent_number = "";
                    string current_year_week = "";
                    while ((line = reader.ReadLine()) != null)
                    {
                        lineNumber++;

                        // Skip empty lines
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        string[] columns = line.Split(',');

                        if (columns.Length != 6)
                        {
                            return BadRequest(
                                $"Invalid file format. Line {lineNumber} contains {columns.Length} columns. Expected exactly 6 columns.");
                        }

                        if (agent_number == "")
                        {
                            agent_number = CSHelper.GetStringFromTxt(columns, 0);
                            if (agent_number != "74717")
                            {
                                return BadRequest($"Invalid file.");
                            }
                        }

                        try
                        {
                            if (current_year_week == "")
                            {
                                current_year_week = DateTime.Now.ToString("yyyy") + CSHelper.GetWeekOfYear(DateTime.Today).ToString();
                            }

                            MBInventoryData record = new MBInventoryData
                            {

                                sku = CSHelper.GetStringFromTxt(columns, 1),
                                licensee_number = CSHelper.GetStringFromTxt(columns, 2),
                                

                                onhand_cases = CSHelper.GetIntFromTxt(columns, 4),
                                onhand_bottles = CSHelper.GetIntFromTxt(columns, 5),
                                import_date = DateTime.Today.ToString("yyyy-MM-dd"),
                                year_week = DateTime.Now.ToString("yyyy")+CSHelper.GetWeekOfYear(DateTime.Today).ToString(),
                               
                            };

                            parsedRows.Add(record);
                        }
                        catch (Exception ex)
                        {
                            return BadRequest($"Error parsing line {lineNumber}: {ex.Message}");
                        }
                    }

                    if (parsedRows.Count == 0)
                    {
                        return BadRequest("The file does not contain any valid data.");
                    }

                    if (parsedRows.Count > 0)
                    {
                        DAL_Inventory dal = new DAL_Inventory();
                        //string ficalweek = 
                        dal.clearInventory(current_year_week, 3); // clear temp table before inserting new data

                        dal.BulkInsertMBLInventory(parsedRows);
                    }
                    else
                    {
                        // No valid parsed rows
                        return BadRequest("Please upload a correct .dat file.");
                    }
                   
                }

                return Json(new
                {
                    success = true,

                });


            }
            catch (Exception ex)
            {
                return BadRequest("Error processing the file: " + ex.Message);
            }
            finally
            {
                datFileStream?.Dispose();
            }
        }

        // Helper method to process a single file
        //private (string Error, NewCustomerProductResult NewItems) ProcessSingleFile(IFormFile file)
        private (string Error, NewCustomerProductResult? NewItems) ProcessSingleFile(IFormFile file)
        {
            Stream? datFileStream = null;
            string? datFileName = null;

            try
            {
                // Check file extension - must be .dat or .zip
                bool isZip = file.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
                bool isDat = file.FileName.EndsWith(".dat", StringComparison.OrdinalIgnoreCase);

                if (!isZip && !isDat)
                {
                    return ("Please upload a correct .dat file.", null);
                }

                if (isZip)
                {
                    // Handle zip file
                    using (var zipArchive = new ZipArchive(file.OpenReadStream(), ZipArchiveMode.Read))
                    {
                        // Find .dat file in the zip
                        var datEntry = zipArchive.Entries.FirstOrDefault(e => e.Name.EndsWith(".dat", StringComparison.OrdinalIgnoreCase));

                        if (datEntry == null)
                        {
                            return ("Please upload a correct .dat file.", new NewCustomerProductResult());
                        }

                        // Extract .dat file to memory stream
                        datFileStream = new MemoryStream();
                        using (var entryStream = datEntry.Open())
                        {
                            entryStream.CopyTo(datFileStream);
                            datFileStream.Position = 0;
                        }
                        datFileName = datEntry.Name;
                    }
                }
                else if (isDat)
                {
                    // Direct .dat file
                    datFileStream = new MemoryStream();
                    file.OpenReadStream().CopyTo(datFileStream);
                    datFileStream.Position = 0;
                    datFileName = file.FileName;
                }

                // Parse the .dat file
                var parsedRows = new List<ONLCBOData>();

                using (var reader = new StreamReader(datFileStream))
                {
                    string? line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Length < 89) continue;

                        string currentAgentCode = line.Substring(55, 4).Trim();

                        // Validate currentAgentCode is numeric
                        if (!int.TryParse(currentAgentCode, out _))
                        {
                            return ("Please upload a correct .dat file.", null);
                        }

                        if (currentAgentCode == "1019")
                        {
                            // Try parse numeric fields safely
                            try
                            {
                                var record = new ONLCBOData
                                {
                                    licensee_number = line.Substring(0, 8).TrimStart('0'),
                                    SKU = line.Substring(8, 7).TrimStart('0'),
                                    product_name = line.Substring(15, 17).Trim(),
                                    SetSubsetCode = line.Substring(32, 6),
                                    SetSubsetName = line.Substring(38, 17).Trim(),
                                    AgentCode = int.Parse(currentAgentCode),
                                    AgentName = line.Substring(59, 13).Trim(),
                                    units_sold = int.Parse(line.Substring(72, 7)),
                                    parent_licensee_number = line.Substring(79, 4),
                                    year_week = line.Substring(83, 6)
                                };

                                parsedRows.Add(record);
                            }
                            catch
                            {
                                return ("Please upload a correct .dat file.", null);
                            }
                        }
                    }
                }

                // If validation passed and we have parsed rows, insert to temp and import
                if (parsedRows.Count > 0)
                {
                    DAL_Sales dal = new DAL_Sales();
                    dal.clearSaleTemp(); // clear temp table before inserting new data

                    foreach (var r in parsedRows)
                    {
                        dal.Insert_To_SalesTemp(r);
                    }

                    var newItems = dal.importONLCBOSalesFromTemp(); // Move data from temp to ssds_sale_on table and get new customers/products

                    return (null, newItems); // Success with results
                }
                else
                {
                    // No valid parsed rows
                    return ("Please upload a correct .dat file.", null);
                }
            }
            catch (Exception ex)
            {
                return ("Please upload a correct .dat file.", null);
            }
            finally
            {
                datFileStream?.Dispose();
            }
        }

     
    }
}
