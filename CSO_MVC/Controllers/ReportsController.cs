using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using CSO_MVC.BAL;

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
    }
}
