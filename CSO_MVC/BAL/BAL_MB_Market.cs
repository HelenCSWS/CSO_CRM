using CSO_MVC.CSHelpers;
using CSO_MVC.DAL;
using CSO_MVC.Models;

namespace CSO_MVC.BAL
{
    public class BAL_MB_Market
    {
        

        public ProcessFileResult ProcessFile(IFormFile file)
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

        private int[] GetMonthlyValues(string[] columns, int currentMonth)
        {
            int[] mt = new int[12];

            int columnIndex = 5;
            int month = currentMonth;

            for (int i = 0; i < 12; i++)
            {
                mt[i] = CSHelper.GetIntFromTxt(columns, columnIndex);

                columnIndex++;
                //month--;

                //if (month == 0)
                //{
                //    month = 12;
                //}

            }

            return mt;
        }
    }
}
