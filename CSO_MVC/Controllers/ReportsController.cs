using Microsoft.AspNetCore.Mvc;

namespace CSO_MVC.Controllers
{
    public class ReportsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult SalesReports()
        {
            return View();
        }
    }
}
