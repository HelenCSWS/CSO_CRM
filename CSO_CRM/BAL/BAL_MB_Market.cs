using CSO_CRM.CSHelpers;
using CSO_CRM.DAL;
using CSO_CRM.Models;
using Microsoft.AspNetCore.Mvc;

namespace CSO_CRM.BAL
{
    public class BAL_MB_Market
    {
        

        public ProcessFileResult ProcessMBSalesFile(IFormFile file)
        {
            Stream? datFileStream = null;

            try
            {
                bool isDat = file.FileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase);

                if (!isDat)
                {
                    return new ProcessFileResult
                    {
                        Success = false,
                        Message = "Please upload a correct .txt file."
                    };
                }

                datFileStream = new MemoryStream();
                file.OpenReadStream().CopyTo(datFileStream);
                datFileStream.Position = 0;

                var parsedRows = new List<MBLLSales>();

                using (var reader = new StreamReader(datFileStream))
                {
                    string? line;
                    int lineNumber = 0;
                    string agent_number = "";
                    string current_year_week = "";

                    while ((line = reader.ReadLine()) != null)
                    {
                        lineNumber++;

                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        string[] columns = line.Split(',');

                        if (columns.Length != 17)
                        {
                            return new ProcessFileResult
                            {
                                Success = false,
                                Message = $"Invalid file format. Line {lineNumber} contains {columns.Length} columns. Expected exactly 17 columns."
                            };
                        }

                        if (agent_number == "")
                        {
                            agent_number = CSHelper.GetStringFromTxt(columns, 2);

                            if (agent_number != "74717")
                            {
                                return new ProcessFileResult
                                {
                                    Success = false,
                                    Message = "Invalid file."
                                };
                            }
                        }

                        try
                        {
                            if (current_year_week == "")
                            {
                                current_year_week = DateTime.Now.ToString("yyyy") +
                                                    CSHelper.GetWeekOfYear(DateTime.Today);
                            }

                            int[] mt = GetMonthlyValues(columns, DateTime.Now.Month);

                           parsedRows.Add(new MBLLSales
                            {
                                customer_no = CSHelper.GetStringFromTxt(columns, 0).Trim('"'),
                                customer_name = CSHelper.GetStringFromTxt(columns, 1).Trim('"'),

                                sku = CSHelper.GetStringFromTxt(columns, 4),
                                p=mt,
                                import_date = DateTime.Today.ToString("yyyy-MM-dd"),
                                year_week = DateTime.Now.ToString("yyyy") +
                                CSHelper.GetWeekOfYear(DateTime.Today)
                            });
                        }
                        catch (Exception ex)
                        {
                            return new ProcessFileResult
                            {
                                Success = false,
                                Message = $"Error parsing line {lineNumber}: {ex.Message}"
                            };
                        }
                    }

                    if (parsedRows.Count == 0)
                    {
                        return new ProcessFileResult
                        {
                            Success = false,
                            Message = "The file does not contain any valid data."
                        };
                    }

                    DAL_Sales dal = new DAL_Sales();

                    dal.ClearSalesTable(current_year_week, 34);
                    dal.BulkInsertMBLStoreSales(parsedRows);
                }

                return new ProcessFileResult
                {
                    Success = true
                };
            }
            finally
            {
                datFileStream?.Dispose();
            }
        }

        public ProcessFileResult UploadMBLInventory(IFormFile file)
        {
           
            Stream? datFileStream = null;


            try
            {
                // Check file extension - must be .dat or .zip
                bool isDat = file.FileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase);

                if (!isDat)
                {
                    return new ProcessFileResult
                    {
                        Success = false,
                        Message = "Please upload a correct .txt file."
                    };
                }

                if (isDat)
                {
                    // Direct .dat file
                    datFileStream = new MemoryStream();
                    file.OpenReadStream().CopyTo(datFileStream);
                    datFileStream.Position = 0;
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

                            return new ProcessFileResult
                            {
                                Success = false,
                                Message = $"Invalid file format. Line {lineNumber} contains {columns.Length} columns. Expected exactly 6 columns."
                            };
                        }

                        if (agent_number == "")
                        {
                            agent_number = CSHelper.GetStringFromTxt(columns, 0);
                            if (agent_number != "74717")
                            {
                                return new ProcessFileResult
                                {
                                    Success = false,
                                    Message = "Invalid file format."
                                };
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
                                year_week = DateTime.Now.ToString("yyyy") + CSHelper.GetWeekOfYear(DateTime.Today).ToString(),
                            };

                            parsedRows.Add(record);
                        }
                        catch (Exception ex)
                        {
                            return new ProcessFileResult
                            {
                                Success = false,
                                Message = $"Error parsing line {lineNumber}: {ex.Message}"
                            };
                            //return BadRequest($"Error parsing line {lineNumber}: {ex.Message}");
                        }
                    }

                    if (parsedRows.Count == 0)
                    {
                        // return BadRequest("The file does not contain any valid data.");

                        return new ProcessFileResult
                        {
                            Success = false,
                            Message = "The file does not contain any valid data."
                        };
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
                        //   return BadRequest("Please upload a correct .dat file.");
                        return new ProcessFileResult
                        {
                            Success = false,
                            Message = "Please upload a correct .dat file."
                        };
                    }
                }

                //return Json(new
                //{
                //    success = true,
                //    import_date = DateTime.Today.ToString("yyyy-MM-dd")

                //});

                return new ProcessFileResult
                {
                    Success = true,
                    import_date = DateTime.Today.ToString("yyyy-MM-dd")
                };

            }
            catch (Exception ex)
            {
                // return BadRequest("Error processing the file: " + ex.Message);

                return new ProcessFileResult
                {
                    Success = false,
                    Message = "Error processing the file: " + ex.Message    
                };
            }
            finally
            {
                datFileStream?.Dispose();
            }
        }
        private int[] GetMonthlyValues(string[] columns, int currentMonth)
        {
            int[] mt = new int[12];

            int columnIndex = 5;
            int month = currentMonth - 1; // September (9) -> index 8

            for (int i = 0; i < 12; i++)
            {
                mt[month] = CSHelper.GetIntFromTxt(columns, columnIndex);

                columnIndex++;
                month--;

                // After January (index 0), go to December (index 11)
                if (month < 0)
                {
                    month = 11;
                }
            }

            return mt;
        }
    }
}
