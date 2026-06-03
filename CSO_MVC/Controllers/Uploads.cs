using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using ClosedXML.Excel;
using CSO_MVC.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http.Features;
using CSO_MVC.DAL;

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

        public IActionResult ONCustomers()
        {
            return View();
        }

        // Diagnostic endpoint to check server limits
        [HttpGet]
        public IActionResult DiagnosticInfo()
        {
            var formFeature = HttpContext.Features.Get<IFormFeature>();
            var limits = HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();

            var diagnostics = new
            {
                ServerTime = DateTime.UtcNow,
                Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Unknown",
                MaxRequestBodySize = limits?.MaxRequestBodySize,
                FormOptionsMultipartBodyLengthLimit = "Check logs",
                Information = new string[] {
                    "If MaxRequestBodySize is null, it means default limits",
                    "Check Program.cs for FormOptions configuration",
                    "Check web.config for IIS limits",
                    "Check server logs for detailed error information"
                }
            };

            Console.WriteLine($"[Diagnostic] Max Request Body Size: {limits?.MaxRequestBodySize}");
            return Json(diagnostics);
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

        // Helper method to process a single file
        private (string Error, NewCustomerProductResult NewItems) ProcessSingleFile(IFormFile file)
        {
            Stream datFileStream = null;
            string datFileName = null;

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
                            return ("Please upload a correct .dat file.", null);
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
                    string line;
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
                                    licensee_number = long.Parse(line.Substring(0, 8)),
                                    SKU = long.Parse(line.Substring(8, 7)),
                                    product_name = line.Substring(15, 17).Trim(),
                                    SetSubsetCode = int.Parse(line.Substring(32, 6)),
                                    SetSubsetName = line.Substring(38, 17).Trim(),
                                    AgentCode = int.Parse(currentAgentCode),
                                    AgentName = line.Substring(59, 13).Trim(),
                                    units_sold = int.Parse(line.Substring(72, 7)),
                                    parent_licensee_number = int.Parse(line.Substring(79, 4)),
                                    year_week = long.Parse(line.Substring(83, 6))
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
