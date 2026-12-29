using Microsoft.AspNetCore.Mvc;
using CSO_MVC.BAL;
using CSO_MVC.DAL;
using CSO_MVC.Services;

namespace CSO_MVC.Controllers
{
    public class SearchController : Controller
    {
        private readonly IWebHostEnvironment _environment;
        private readonly BAL_Search _search;
        private readonly DAL_Helpers _helpers;
        private readonly ICurrentUser _currentUser;

        public SearchController(IWebHostEnvironment environment, BAL_Search search,
            DAL_Helpers helpers, ICurrentUser currentUser)
        {
            _environment = environment;
            _search = search;
            _helpers = helpers;
            _currentUser = currentUser;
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

        [HttpGet]
        public IActionResult FilterOptions(int provinceId)
        {
            if (!CanSearchProvince(provinceId)) return Forbid();
            var years = _helpers.getSalesYear(provinceId);
            return Json(new
            {
                storeTypes = _helpers.getStoreType(provinceId)
                    .Select(type => new { value = type.StoreTypeId, label = type.LicenseName }),
                users = _helpers.getSCUsersByProvince(provinceId)
                    .Select(user => new { value = user.UserId, label = user.FullName }),
                years,
                months = years.Count > 0 ? _helpers.getSalesMonth(years[0], provinceId) : new List<int>()
            });
        }

        [HttpGet]
        public IActionResult SalesMonths(int year, int provinceId)
        {
            if (!CanSearchProvince(provinceId)) return Forbid();
            return Json(_helpers.getSalesMonth(year, provinceId));
        }

        [HttpGet]
        public async Task<IActionResult> ProductSuggestions(
            int productType, int provinceId, string term = "", bool startsWith = false,
            CancellationToken cancellationToken = default)
        {
            if (!CanSearchProvince(provinceId)) return Forbid();
            if (productType is not (1 or 2)) return BadRequest("Choose a valid product type.");
            return Json(await _search.SearchProductSuggestions(
                productType, provinceId, term, startsWith, cancellationToken));
        }

        [HttpGet]
        public async Task<IActionResult> SearchProducts(
            [FromQuery] ProductCustomerSearchRequest request,
            CancellationToken cancellationToken = default)
        {
            if (!CanSearchProvince(request.ProvinceId)) return Forbid();
            if (request.ProductType is not (1 or 2) ||
                string.IsNullOrWhiteSpace(request.CspcCode) || request.CspcCode.Length > 10 ||
                request.Year is < 1 or > 9998 ||
                (!request.IsYtd && request.Month is not (>= 1 and <= 12)))
                return BadRequest("Choose a product and a valid sales period.");

            var results = await _search.SearchProductCustomers(request, cancellationToken);
            return View(results);
        }

        [HttpGet]
        public async Task<IActionResult> CustomerResults(
            string searchBy, int provinceId, bool isStartWith, bool isOOB,
            int? storeTypeId, int? userId, string searchValue = "", int page = 1,
            CancellationToken cancellationToken = default)
        {
            if (!CanSearchProvince(provinceId)) return Forbid();
            int searchById = searchBy switch
            {
                "customer" => 0,
                "store-number" => 1,
                "street-name" => 2,
                "city" => 3,
                _ => -1
            };
            if (searchById < 0) return BadRequest("Choose a valid search field.");

            var results = await _search.searchCustomer(searchById, provinceId, isStartWith, isOOB,
                storeTypeId, userId, searchValue, page, cancellationToken);
            return PartialView("SearchCustomers", results);
        }

        private bool CanSearchProvince(int provinceId)
        {
            var user = _currentUser.User;
            return user is not null && provinceId > 0 &&
                (user.ProvinceId == 0 || user.ProvinceId == provinceId);
        }
    }
}
