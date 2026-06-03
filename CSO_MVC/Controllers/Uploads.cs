using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using ClosedXML.Excel;
using CSO_MVC.Models;
using Microsoft.AspNetCore.Mvc;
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
        public IActionResult UploadONSales(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest(new { error = "Please upload a correct .dat file." });

            Stream datFileStream = null;
            string datFileName = null;

            // Check file extension - must be .dat or .zip
            bool isZip = file.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
            bool isDat = file.FileName.EndsWith(".dat", StringComparison.OrdinalIgnoreCase);

            if (!isZip && !isDat)
            {
                return BadRequest(new { error = "Please upload a correct .dat file." });
            }

            try
            {
                if (isZip)
                {
                    // Handle zip file
                    using (var zipArchive = new ZipArchive(file.OpenReadStream(), ZipArchiveMode.Read))
                    {
                        // Find .dat file in the zip
                        var datEntry = zipArchive.Entries.FirstOrDefault(e => e.Name.EndsWith(".dat", StringComparison.OrdinalIgnoreCase));

                        if (datEntry == null)
                        {
                            return BadRequest(new { error = "Please upload a correct .dat file." });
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
                            return BadRequest(new { error = "Please upload a correct .dat file." });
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
                                return BadRequest(new { error = "Please upload a correct .dat file." });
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

                    // Create Excel workbook in-memory (commented out - keep for reference)
                    /*
                    using (var workbook = new XLWorkbook())
                    {
                        var worksheet = workbook.Worksheets.Add("Filtered Sales Data");

                        var headers = new string[] { "Licensee #", "LCBO No", "Name", "Set/Subset Code", "Set/Subset Name", "Agent Code", "Agent Name", "Units Sold", "Loc #", "Year/Week" };
                        for (int i = 0; i < headers.Length; i++) worksheet.Cell(1, i + 1).Value = headers[i];

                        for (int i = 0; i < parsedRows.Count; i++)
                        {
                            worksheet.Cell(i + 2, 1).Value = parsedRows[i].licensee_number;
                            worksheet.Cell(i + 2, 2).Value = parsedRows[i].SKU;
                            worksheet.Cell(i + 2, 3).Value = parsedRows[i].product_name;
                            worksheet.Cell(i + 2, 4).Value = parsedRows[i].SetSubsetCode;
                            worksheet.Cell(i + 2, 5).Value = parsedRows[i].SetSubsetName;
                            worksheet.Cell(i + 2, 6).Value = parsedRows[i].AgentCode;
                            worksheet.Cell(i + 2, 7).Value = parsedRows[i].AgentName;
                            worksheet.Cell(i + 2, 8).Value = parsedRows[i].units_sold;
                            worksheet.Cell(i + 2, 9).Value = parsedRows[i].parent_licensee_number;
                            worksheet.Cell(i + 2, 10).Value = parsedRows[i].year_week;
                        }

                        worksheet.Columns().AdjustToContents();
                        worksheet.Row(1).Style.Font.Bold = true;
                        worksheet.Row(1).Style.Fill.BackgroundColor = XLColor.FromHtml("#2F5597");
                        worksheet.Row(1).Style.Font.FontColor = XLColor.White;

                        using (var stream = new MemoryStream())
                        {
                            workbook.SaveAs(stream);
                            var bytes = stream.ToArray();
                            var excelBase64 = Convert.ToBase64String(bytes);

                            // Return new customers/products and base64 Excel for client to download and display
                            //return Json(new
                            //{
                            //    newItems = newItems,
                            //    excelBase64 = excelBase64,
                            //    excelFileName = "Filtered_Clean_Sales.xlsx",
                            //    excelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
                            //});
                        }
                    }
                    */

                    // Return new customers/products only
                    return Json(new { newItems = newItems });
                }
                else
                {
                    // No valid parsed rows
                    return BadRequest(new { error = "Please upload a correct .dat file." });
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Please upload a correct .dat file." });
            }
            finally
            {
                datFileStream?.Dispose();
            }
        }

    }


}


