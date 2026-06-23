using ClosedXML.Excel;
using CSO_MVC.BAL;
using CSO_MVC.BAL_EXCEL;
using CSO_MVC.DAL;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Data;
using System.Net.NetworkInformation;

namespace CSO_MVC.Controllers
{
    public class ReportsController : Controller
    {
        private readonly BAL_Reports _balReports = new BAL_Reports();

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult SalesReports()
        {
            var products = _balReports.GetCSWSProductBrand();

            ViewBag.CSWSProducts = new SelectList(products, "EstateId", "EstateName");

            return View();
        }

        public IActionResult MarketSalesReport()
        {
            return View();
        }

        public IActionResult LCBOSalesReport()
        {
            return View();
        }
        // Returns JSON array of years (or months if year provided) for a province
        [HttpGet]
        public IActionResult GetMarketSalePeriod(int provinceId, int? year)
        {
            var list = _balReports.GetMarketSalePeriod(provinceId, year);
            return Json(list);
        }

        public IActionResult DownloadSalesReport(int estate_id, string fromDate, string toDate)
        {
            if (!DateTime.TryParse(fromDate, out var from))
                from = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            if (!DateTime.TryParse(toDate, out var to))
                to = DateTime.Today;

            var fileBytes = _balReports.GetCSWSProductsSalesReport(estate_id, from, to);
            var fileName = "CS Sales Summary Report.xlsx";

            return File(fileBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }

        public IActionResult DownloadSalesReport_org(int estate_id, string fromDate, string toDate)
        {
            if (!DateTime.TryParse(fromDate, out var from))
                from = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            if (!DateTime.TryParse(toDate, out var to))
                to = DateTime.Today;

            var fileBytes = _balReports.GetCSWSProductsSalesReport(estate_id, from, to);
            var fileName = "CSWS Products Sales Summary Report.xlsx";

            return File(fileBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }

        // Called from SalesReports view to load orders into BAL and return a simple JSON result
        [HttpGet]
        public IActionResult CreateOrders(int estate_id, string fromDate, string toDate)
        {
            if (!DateTime.TryParse(fromDate, out var from))
                from = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            if (!DateTime.TryParse(toDate, out var to))
                to = DateTime.Today;

            var rows = _balReports.GetCSWSProductsOrders(estate_id, from, to);

            return Json(new { success = true, count = rows?.Count ?? 0 });
        }

        // Download Market Sales Report Excel
        [HttpGet]
        public IActionResult DownloadMarketSalesReport(
            int sale_year, int sale_month, int report_type, int province_id)
        {
            // Map UI report_type + province to commissionTypeID
            // BC (1): 1=Licensee, 2=BCLDB, 3=BCLDB and Regular
            // Alberta (2): always commissionTypeID 4
            int commissionTypeID = province_id == 2 ? 4 : report_type;

            var excel = new excelTeamSalesSummeryReports();
            var fileBytes = excel.GenerateReport(
                sale_month, sale_year, commissionTypeID, province_id);

            string storeType = commissionTypeID switch
            {
                1 => "All Stores",
                2 => "BCLDB",
                3 => "BCLDB and All Stores",
                4 => "Alberta Stores",
                _ => ""
            };
            string monthName = System.Globalization.CultureInfo
                .CurrentCulture.DateTimeFormat.GetMonthName(sale_month);

            string fileName = commissionTypeID == 2
                ? $"All sales through {storeType} stores for {monthName} - {sale_year}.xlsx"
                : $"All consultants - {storeType} - {monthName} - {sale_year}.xlsx";

            return File(fileBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }

        [HttpPost]
        public IActionResult GetLCBOSalesByWeek(string start_yearweek, string end_yearweek)
        {

            DAL_Reports dalOnSales = new DAL_Reports();
            DataTable dt = dalOnSales.Get_LCBOSalesDataByWeek(start_yearweek, end_yearweek);           
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("LCBO Sales Data");

                int row = 1;

                worksheet.Cell(row, 1).Value = "LCBO Sales "+ start_yearweek +" - " +end_yearweek;

                worksheet.Row(1).Height = 20;
                worksheet.Row(1).Style.Font.Bold = true;

                row =2;

                var headers = new string[] { "Product", "SKU", "Units", "Cases", "Customer", "Licensee#", "Address", "City", "Poastal Code" };
                int i = 0;
                for (i = 0; i < headers.Length; i++) worksheet.Cell(row, i + 1).Value = headers[i];

                row++;

                //string lastProductName = null;
                //string lastSKU = null;

                foreach (DataRow salesRow in dt.Rows)
                {
                    // Because these properties are now types like int/long, 
                    // ClosedXML writes them to Excel as numbers (no leading zeros).

                    string currentProductName = salesRow["product_name"]?.ToString() ?? string.Empty;// salesRow["product_name"].ToString();
                    string currentSKU = salesRow["skua"]?.ToString() ?? string.Empty; //salesRow["skua"].ToString();

             
                    //// Only write product name if it's different from previous row
                    //if (currentProductName != lastProductName)
                    //{
                    //    worksheet.Cell(row, 1).Value = currentProductName;
                    //    lastProductName = currentProductName;
                    //}
                    //else
                    //{
                    //    worksheet.Cell(row, 1).Value = ""; // or skip entirely
                    //}

                    //if(currentSKU != lastSKU)   {
                    //    worksheet.Cell(row, 2).Value = currentSKU;
                    //    lastSKU= currentSKU;
                    //}
                    //else
                    //{
                    //    worksheet.Cell(row, 2).Value = ""; // or skip entirely
                    //}



                    worksheet.Cell(row, 1).Value = salesRow["product_name"].ToString();
                    worksheet.Cell(row, 2).Value = salesRow["skua"].ToString();
                    worksheet.Cell(row, 3).Value = salesRow["units"].ToString();
                    worksheet.Cell(row, 4).Value = salesRow["cases"].ToString();
                    worksheet.Cell(row, 5).Value = salesRow["customer_name"].ToString();
                    worksheet.Cell(row, 6).Value = salesRow["licensee_number"].ToString();
                    worksheet.Cell(row, 7).Value = salesRow["address"].ToString();
                    worksheet.Cell(row, 8).Value = salesRow["city"].ToString();
                    worksheet.Cell(row, 9).Value = salesRow["postal_code"].ToString();

                    row++;
                   
                }

                worksheet.Columns().AdjustToContents();
                worksheet.Row(2).Style.Font.Bold = true;
               // worksheet.Row(2).Style.Fill.BackgroundColor = XLColor.FromHtml("#2F5597");
                worksheet.Range("A2:I2").Style.Fill.BackgroundColor = XLColor.FromHtml("#2F5597");
                worksheet.Row(2).Style.Font.FontColor = XLColor.White;
                worksheet.Row(2).Height = 30;
                worksheet.Row(2).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "LCBO_Sales.xlsx");
                }
            }

        }

        [HttpPost]
        public IActionResult GetLCBOInventory()
        {

            DAL_Reports dalOnReports = new DAL_Reports();

            DataTable dtData = dalOnReports.Get_LCBOInventory();

            DataTable dtInventory = dalOnReports.Get_LCBO_Distribution_Products();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("LCBO Products Distribution");

                int row = 1;

                worksheet.Cell(row, 1).Value = "ONTARIO PRODUCT DISTRIBUTION ";

                worksheet.Row(1).Height = 20;
                worksheet.Row(1).Style.Font.Bold = true;

                row = 1;

                int col = 7;

                foreach (DataRow dr in dtInventory.Rows)
                {

                    var cell = worksheet.Cell(row, col);
                    cell.Value = dr["product_name"].ToString();

                    // Rotate text vertically
                    cell.Style.Alignment.TextRotation = 90;

                    col++;
                }

                // sub header
                row = 2;

                var headers = new string[] { "Store", "Dist", "Class", "Address", "City", "Sales Rep"};
                int i = 0;
                for (i = 0; i < headers.Length; i++) worksheet.Cell(row, i + 1).Value = headers[i];

                // Apply filter to header row
                worksheet.Range(row, 1, row, headers.Length).SetAutoFilter();

                //products sku
                col = 7;
                foreach (DataRow dr in dtInventory.Rows)
                {
                    var cell = worksheet.Cell(row, col);
                    cell.Value = dr["sku"].ToString();

                    // Rotate text vertically
                    cell.Style.Alignment.TextRotation = 90;

                    col++;
                }
                worksheet.Row(row).Style.Font.Bold = true;

                row++;

                string currentSKU = "";
                string displaySKU = "";
                string currentStore = "";

                string lastStore = "";


                foreach (DataRow dtRow in dtData.Rows)
                {
                    currentStore = dtRow["licensee_number"]?.ToString() ?? string.Empty; //salesRow["skua"].ToString();
                    currentSKU = dtRow["sku"]?.ToString() ?? string.Empty; //salesRow["skua"].ToString();
                    if (currentStore != lastStore)
                    {
                        worksheet.Cell(row, 1).Value = dtRow["licensee_number"].ToString();
                        worksheet.Cell(row, 2).Value = dtRow["dist"].ToString();
                        worksheet.Cell(row, 3).Value = dtRow["class"].ToString();
                        worksheet.Cell(row, 4).Value = dtRow["address"].ToString();
                        worksheet.Cell(row, 5).Value = dtRow["city"].ToString();
                        worksheet.Cell(row, 6).Value = dtRow["first_name"].ToString();

                        lastStore = currentStore;
                    }
                    else
                    {
                        
                        foreach (DataRow dr in dtInventory.Rows)
                        {
                            displaySKU = dr["sku"]?.ToString() ?? string.Empty; //salesRow["skua"].ToString();
                            if (currentSKU == displaySKU)
                            {
                                int colIndex = 7 + dtInventory.Rows.IndexOf(dr);
                                worksheet.Cell(row, colIndex).Value = dtRow["listing_status"].ToString()+dtRow["bottle_on_hand"].ToString();
                            }
                        }
                    }
                }

                worksheet.Columns().AdjustToContents();
                worksheet.Row(1).Height = 125; // big title 
                //worksheet.Row(2).Style.Font.Bold = true;

                //worksheet.Range("A2:I2").Style.Fill.BackgroundColor = XLColor.FromHtml("#2F5597");
                //worksheet.Row(2).Style.Font.FontColor = XLColor.White;

                //worksheet.Row(2).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "ON Product Distribution.xlsx");
                }
            }

        }
    }
}
