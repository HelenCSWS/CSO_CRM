using ClosedXML.Excel;
using CSO_MVC.BAL;
using CSO_MVC.BAL_EXCEL;
using CSO_MVC.CSHelpers;
using CSO_MVC.DAL;
using DocumentFormat.OpenXml.Office2010.PowerPoint;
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
        private readonly DAL_Reports _dalReports = new DAL_Reports();

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult CPGSalesReports()
        {
            var products = _balReports.GetCSWSProductBrand();

            ViewBag.CSWSProducts = new SelectList(products, "EstateId", "EstateName");

            return View();
        }

        public IActionResult MarketSalesReport()
        {
            return View();
        }

        public IActionResult ONSalesReport()
        {
            DataTable reportDateInfo = _dalReports.Get_Lastest_LCBO_Fiscal_Week();
            ViewBag.reportWeek = reportDateInfo.Rows.Count > 0 ? reportDateInfo.Rows[0]["import_date"].ToString() : "";
            return View();
        }

        public IActionResult LCBOProductsDistribution()
        {
            DAL_Reports dalReports = new DAL_Reports();

            
            DateTime lastDate = dalReports.Get_Lastest_Distribution_Date();
            ViewBag.ImportDate = lastDate.ToString("yyyy-MM-dd");

            DataTable reportDateInfo = dalReports.Get_LCBO_Fiscal_Week(lastDate);
            ViewBag.reportWeek = reportDateInfo.Rows.Count > 0 ? reportDateInfo.Rows[0]["week"].ToString() : "";



            return View();
        }

        public IActionResult MBLProductsDistribution()
        {
            DAL_Reports dalReports = new DAL_Reports();

            DateTime lastDate = dalReports.Get_Lastest_Distribution_Date(3);
           ViewBag.ImportDate = lastDate.ToString("yyyy-MM-dd");
            ViewBag.reportWeek = CSHelper.GetWeekOfYear(lastDate).ToString();


            return View();
        }

        public IActionResult MBItemsReport()
        {
            DAL_Reports dalReports = new DAL_Reports();

            DateTime lastDate = dalReports.Get_Lastest_ReportDate(33);
            ViewBag.ImportDate = lastDate.ToString("yyyy-MM-dd");
           
           

            return View();
        }

        public IActionResult MBLLStoreSalesReport()
        {
            DAL_Reports dalReports = new DAL_Reports();

            DateTime lastDate = dalReports.Get_Lastest_ReportDate(34);
            ViewBag.ImportDate = lastDate.ToString("yyyy-MM-dd");
            ViewBag.reportWeek = CSHelper.GetWeekOfYear(lastDate).ToString();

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
            BAL_ON_Reports balONReport= new BAL_ON_Reports();
            DAL_Reports dalOnReports = new DAL_Reports();

            DataTable dtInventory = dalOnReports.Get_InventoryDetails(5);

            if (dtInventory.Rows.Count == 0)
            {
                return Json(new { success = false, message = "No inventory data found." });
            }

            DataTable dtDisplayProducts = dalOnReports.Get_Distribution_Products(5);

            DateTime reportDate = dalOnReports.Get_Lastest_Distribution_Date();

            string reportDateString = reportDate.ToString("yyyy-MM-dd");
      

            using (var workbook = new XLWorkbook())
            {
                balONReport.CreateLCBOInventoryDetialsSheet(
                              workbook,
                              dtInventory,
                              dtDisplayProducts);


                balONReport.CreateLCBOSummaryHistorySheet(
                              workbook,
                              dtInventory,
                              dtDisplayProducts,
      
                              reportDate);

                balONReport.CreateFiscoCalendarSheet(workbook);
                // Summary details


                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "ON Product Distribution server.xlsx");
                }
            }

        }

        [HttpPost]
        public IActionResult GetMBLInventory()
        {
            BAL_ON_Reports balONReport = new BAL_ON_Reports();
            DAL_Reports dalOnReports = new DAL_Reports();

            DataTable dtInventory = dalOnReports.Get_InventoryDetails(3);

            if (dtInventory.Rows.Count == 0)
            {
                return Json(new { success = false, message = "No inventory data found." });
            }

            DataTable dtDisplayProducts = dalOnReports.Get_Distribution_Products(3);

            DateTime reportDate = dalOnReports.Get_Lastest_Distribution_Date(3);

            string reportDateString = reportDate.ToString("yyyy-MM-dd");

            using (var workbook = new XLWorkbook())
            {
                balONReport.CreateInventoryDetialsSheet(
                              workbook,
                              dtInventory,
                              dtDisplayProducts,
                              3);

                balONReport.CreateSummaryHistorySheet(
                              workbook,
                              dtInventory,
                              dtDisplayProducts,
                              reportDate,3);

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "ON Product Distribution server.xlsx");
                }
            }
        }

        [HttpPost]
        public IActionResult GetStoreDistributionData(int province_id)
        {
            BAL_ON_Reports balONReport = new BAL_ON_Reports();
            DAL_Reports dalOnReports = new DAL_Reports();

          //  DataTable dtInventory = dalOnReports.Get_LCBOInventory();
            DataTable dtInventory = dalOnReports.Get_InventoryDetails(province_id);
            if (dtInventory.Rows.Count == 0)
            {
                return Json(new { success = false, message = "No inventory data found." });
            }

            DataTable dtDisplayProducts = dalOnReports.Get_Distribution_Products(province_id);

            DateTime reportDate = dalOnReports.Get_Lastest_Distribution_Date();

            string reportDateString = reportDate.ToString("yyyy-MM-dd");


            using (var workbook = new XLWorkbook())
            {
                balONReport.CreateLCBOInventoryDetialsSheet(
                              workbook,
                              dtInventory,
                              dtDisplayProducts);


                balONReport.CreateLCBOSummaryHistorySheet(
                              workbook,
                              dtInventory,
                              dtDisplayProducts,

                              reportDate);

                balONReport.CreateFiscoCalendarSheet(workbook);
                // Summary details


                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "ON Product Distribution server.xlsx");
                }
            }

        }


        [HttpPost]
        public IActionResult GET_MB_Items_Report()
        {
            BAL_MB_Reports _balMBReports = new BAL_MB_Reports();

            DAL_Reports _dalReports = new DAL_Reports();

            DataTable dtDataSet = _dalReports.Get_MB_Items();

            if (dtDataSet.Rows.Count == 0)
            {
                return Json(new { success = false, message = "No items data found." });
            }

       
            using (var workbook = new XLWorkbook())
            {
                _balMBReports.Create_MB_Items_Detials_Sheet(
                              workbook,
                              dtDataSet                             
                              );

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "MB Items.xlsx");
                }
            }

        }
        
        [HttpPost]
        public IActionResult GET_MB_Store_Sales_Report()
        {
            BAL_MB_Reports _balMBReports = new BAL_MB_Reports();

            DAL_Reports _dalReports = new DAL_Reports();

            DataTable dtDataSet = _dalReports.Get_MB_Store_Sales();

            if (dtDataSet.Rows.Count == 0)
            {
                return Json(new { success = false, message = "No Sales data found." });
            }

       
            using (var workbook = new XLWorkbook())
            {
                _balMBReports.Create_MB_Store_Sales_Sheet(
                              workbook,
                              dtDataSet                             
                              );

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "MB Store Sales.xlsx");
                }
            }

        }
    }
}
