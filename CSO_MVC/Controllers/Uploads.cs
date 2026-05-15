using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;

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

            // Optional: If you need to physically save the file to wwwroot/uploads directory
            // var uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            // if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);
            // var filePath = Path.Combine(uploadPath, fileName);
            // using (var stream = new FileStream(filePath, FileMode.Create)) { file.CopyTo(stream); }

            // Reply back to JS request with the details
            return Json(new
            {
                fileName = fileName,
                fileSize = fileSize
            });
        }



        [HttpPost]
        public IActionResult ExportDatToExcel(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("Please upload a .dat file.");

            var dataRows = new List<SalesRecord>();

            using (var reader = new StreamReader(file.OpenReadStream()))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Length < 89) continue;

                    string currentAgentCode = line.Substring(55, 4).Trim();

                    if (currentAgentCode == "1019")
                    {
                        var record = new SalesRecord
                        {
                            // Use long.Parse or int.Parse to strip leading zeros
                            LicenseeNumber = long.Parse(line.Substring(0, 8)),
                            LcboNo = long.Parse(line.Substring(8, 7)),
                            LcboName = line.Substring(15, 17).Trim(), // Keep as string (Name)
                            SetSubsetCode = int.Parse(line.Substring(32, 6)),
                            SetSubsetName = line.Substring(38, 17).Trim(), // Keep as string (Name)
                            AgentCode = int.Parse(currentAgentCode),
                            AgentName = line.Substring(59, 13).Trim(),
                            UnitsSold = int.Parse(line.Substring(72, 7)),
                            LocationNumber = int.Parse(line.Substring(79, 4)),
                            YearWeek = long.Parse(line.Substring(83, 6))
                        };
                        dataRows.Add(record);
                    }
                }
            }

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Filtered Sales Data");

                var headers = new string[] { "Licensee #", "LCBO No", "Name", "Set/Subset Code", "Set/Subset Name", "Agent Code", "Agent Name", "Units Sold", "Loc #", "Year/Week" };
                for (int i = 0; i < headers.Length; i++) worksheet.Cell(1, i + 1).Value = headers[i];

                for (int i = 0; i < dataRows.Count; i++)
                {
                    // Because these properties are now types like int/long, 
                    // ClosedXML writes them to Excel as numbers (no leading zeros).
                    worksheet.Cell(i + 2, 1).Value = dataRows[i].LicenseeNumber;
                    worksheet.Cell(i + 2, 2).Value = dataRows[i].LcboNo;
                    worksheet.Cell(i + 2, 3).Value = dataRows[i].LcboName;
                    worksheet.Cell(i + 2, 4).Value = dataRows[i].SetSubsetCode;
                    worksheet.Cell(i + 2, 5).Value = dataRows[i].SetSubsetName;
                    worksheet.Cell(i + 2, 6).Value = dataRows[i].AgentCode;
                    worksheet.Cell(i + 2, 7).Value = dataRows[i].AgentName;
                    worksheet.Cell(i + 2, 8).Value = dataRows[i].UnitsSold;
                    worksheet.Cell(i + 2, 9).Value = dataRows[i].LocationNumber;
                    worksheet.Cell(i + 2, 10).Value = dataRows[i].YearWeek;
                }

                worksheet.Columns().AdjustToContents();
                worksheet.Row(1).Style.Font.Bold = true;
                worksheet.Row(1).Style.Fill.BackgroundColor = XLColor.FromHtml("#2F5597");
                worksheet.Row(1).Style.Font.FontColor = XLColor.White;

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Filtered_Clean_Sales.xlsx");
                }
            }
        }

        // Update the Model types to numeric types
        public class SalesRecord
        {
            public long LicenseeNumber { get; set; }
            public long LcboNo { get; set; }
            public string LcboName { get; set; }
            public int SetSubsetCode { get; set; }
            public string SetSubsetName { get; set; }
            public int AgentCode { get; set; }
            public string AgentName { get; set; }
            public int UnitsSold { get; set; }
            public int LocationNumber { get; set; }
            public long YearWeek { get; set; }
        }
    }

    //// Model to hold the data temporarily
    //public class SalesRecord
    //{
    //    public string LicenseeNumber { get; set; }
    //    public string LcboNo { get; set; }
    //    public string LcboName { get; set; }
    //    public string SetSubsetCode { get; set; }
    //    public string SetSubsetName { get; set; }
    //    public string AgentCode { get; set; }
    //    public string AgentName { get; set; }
    //    public string UnitsSold { get; set; }
    //    public string LocationNumber { get; set; }
    //    public string YearWeek { get; set; }
    //}
}


