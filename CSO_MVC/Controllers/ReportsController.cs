using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using CSO_MVC.BAL;
using CSO_MVC.BAL_EXCEL;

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
    }
}
