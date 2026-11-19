using Microsoft.AspNetCore.Mvc;

namespace CSO_MVC.Controllers
{
    public class SearchController : Controller
    {
        private readonly IWebHostEnvironment _environment;

        public SearchController(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public IActionResult Search()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Styles()
        {
            var path = Path.Combine(_environment.ContentRootPath, "Views", "Search", "search.css");
            return PhysicalFile(path, "text/css");
        }
    }
}
