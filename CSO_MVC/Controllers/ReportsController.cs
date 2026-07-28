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

        public IActionResult ONSalesReport()
        {
            return View();
        }

        public IActionResult LCBOProductsDistribution()
        {
            DAL_Reports dalReports = new DAL_Reports();
     
            DateTime lastDate = dalReports.Get_Lastest_LCBO_Distribution_Date();
            ViewBag.ImportDate = lastDate.ToString("yyyy-MM-dd");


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
        public IActionResult GetLCBOInventory_cht()
        {

            DAL_Reports dalOnReports = new DAL_Reports();

            DataTable dtInventory = dalOnReports.Get_LCBOInventory();

            if (dtInventory.Rows.Count == 0)
            {
                return Json(new { success = false, message = "No inventory data found." });
            }

            DataTable dtDisplayProducts = dalOnReports.Get_LCBO_Distribution_Products();

          

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("LCBO Products Distribution");

               
                int endCol = 7 + dtDisplayProducts.Rows.Count - 1;


                int row = 2;

                worksheet.Cell(row, 1).Value = "ONTARIO PRODUCT DISTRIBUTION ";
                worksheet.Cell(row, 1).Style.Font.FontSize = 24;
                worksheet.Range(row, 1, row, 6).Merge();

                worksheet.Row(2).Height = 130;
               // worksheet.Row(2).Style.Font.Bold = true;

                worksheet.Range(row, 7, row, endCol).Style.Font.Bold = true;


                row = 2;

                int col = 7;

                // display products on for header
                foreach (DataRow dr in dtDisplayProducts.Rows)
                {

                    var cell = worksheet.Cell(row, col);
                    cell.Value = dr["product_name"].ToString();

                    // Rotate text vertically
                    cell.Style.Alignment.TextRotation = 90;
                    
                    col++;
                }
                worksheet.Range(row, 7, row, endCol).Style.Font.Bold = true;

            
                var headers = new string[] { "Store", "Dist", "Class", "Address", "City", "Sales Rep"};
                int i = 0;
                
                
                for (i = 0; i < headers.Length; i++) worksheet.Cell(row, i + 1).Value = headers[i];

                // Apply filter to header row
                worksheet.Range(row, 1, row, endCol).SetAutoFilter();


                //products sku
                col = 7;
        


                var usedRange = worksheet.RangeUsed();

                usedRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                usedRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;


                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "ON Product Distribution server.xlsx");
                }
            }

        }

        public IActionResult GetLCBOInventory()
        {

            DAL_Reports dalOnReports = new DAL_Reports();

            DataTable dtInventory = dalOnReports.Get_LCBOInventory();

            if (dtInventory.Rows.Count == 0)
            {
                return Json(new { success = false, message = "No inventory data found." });
            }

            DataTable dtDisplayProducts = dalOnReports.Get_LCBO_Distribution_Products();

            DateTime reportDate = dalOnReports.Get_Lastest_LCBO_Distribution_Date();
            // reportDate.ToString("yyyy-MM-dd");
            string reportWeek = CSHelper.GetWeekOfYear(reportDate).ToString();

            using (var workbook = new XLWorkbook())
            {
                var detailsWorksheet = workbook.Worksheets.Add("LCBO Products Distribution");

                detailsWorksheet.Style.Font.FontName = "Aptos Narrow";  // font for whole sheet
                detailsWorksheet.Style.Font.FontSize = 9;


                // entire sheet Center align horizontally and vertically in row 1
                detailsWorksheet.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                detailsWorksheet.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                detailsWorksheet.ShowGridLines = false;

                int endCol = 7 + dtDisplayProducts.Rows.Count - 1;


                int row = 2;

                detailsWorksheet.Cell(row, 1).Value = "ONTARIO PRODUCT DISTRIBUTION ";
                detailsWorksheet.Cell(row, 1).Style.Font.FontSize = 24;
                detailsWorksheet.Range(row, 1, row, 6).Merge();

                detailsWorksheet.Row(2).Height = 130;
                // worksheet.Row(2).Style.Font.Bold = true;

                detailsWorksheet.Range(row, 7, row, endCol).Style.Font.Bold = true;



                row = 2;

                int col = 7;

                // display products on for header
                foreach (DataRow dr in dtDisplayProducts.Rows)
                {

                    var cell = detailsWorksheet.Cell(row, col);
                    cell.Value = dr["product_name"].ToString();

                    // Rotate text vertically
                    cell.Style.Alignment.TextRotation = 90;

                    col++;
                }
                detailsWorksheet.Range(row, 7, row, endCol).Style.Font.Bold = true;

                // sub header
                row = 3;

                detailsWorksheet.Row(3).Height = 50;
                detailsWorksheet.Row(3).Style.Font.Bold = true;
                detailsWorksheet.Row(3).Style.Font.FontSize = 10;
                detailsWorksheet.Range(row, 1, row, 6).Style.Fill.BackgroundColor = XLColor.FromHtml("#A6C9EC");

                var headers = new string[] { "Store", "Dist", "Class", "Address", "City", "Sales Rep" };
                int i = 0;


                for (i = 0; i < headers.Length; i++) detailsWorksheet.Cell(row, i + 1).Value = headers[i];

                // Apply filter to header row
                detailsWorksheet.Range(row, 1, row, endCol).SetAutoFilter();
                //products sku
                col = 7;
                foreach (DataRow dr in dtDisplayProducts.Rows)
                {
                    var cell = detailsWorksheet.Cell(row, col);
                   
                    if (long.TryParse(dr["sku"].ToString(), out long skuNumber))
                    {
                        cell.Value = skuNumber;
                    }
                    else
                    {
                        // Fallback to string if it contains letters
                        cell.Value = dr["sku"].ToString();
                    }

                    // Ensure Excel treats it as text
                    cell.Style.NumberFormat.Format = "@";

                    // Rotate text vertically
                    cell.Style.Alignment.TextRotation = 90;

                    col++;
                }


                // Distribution Details
                string currentSKU = "";
                string displaySKU = "";
                string currentStore = "";

                string lastStore = "";


                foreach (DataRow dtRow in dtInventory.Rows)
                {

                    currentStore = dtRow["licensee_number"]?.ToString() ?? string.Empty; //salesRow["skua"].ToString();
                    currentSKU = dtRow["sku"]?.ToString() ?? string.Empty; //salesRow["skua"].ToString();
                    if (currentStore != lastStore)
                    {
                        row++;

                        detailsWorksheet.Row(row).Height = 24;

                        if (long.TryParse(dtRow["licensee_number"].ToString(), out long lic_number))
                        {
                            detailsWorksheet.Cell(row, 1).Value = lic_number;
                        }
                        else
                        {
                            // Fallback to string if it contains letters
                            detailsWorksheet.Cell(row, 1).Value = dtRow["licensee_number"].ToString();
                        }

                        if (long.TryParse(dtRow["dist"].ToString(), out long dist))
                        {
                            detailsWorksheet.Cell(row, 2).Value = dist;
                        }
                        else
                        {
                            // Fallback to string if it contains letters
                            detailsWorksheet.Cell(row, 2).Value = dtRow["dist"].ToString();
                        }


                        detailsWorksheet.Cell(row, 3).Value = dtRow["class"].ToString();
                        detailsWorksheet.Cell(row, 4).Value = dtRow["address"].ToString();
                        detailsWorksheet.Cell(row, 5).Value = dtRow["city"].ToString();
                        detailsWorksheet.Cell(row, 6).Value = dtRow["first_name"].ToString();

                        string usercolor = dtRow["user_color"].ToString();
                        if (usercolor != null && usercolor != "")
                        {
                            usercolor = "#" + usercolor;

                            detailsWorksheet.Cell(row, 6).Style.Fill.BackgroundColor = XLColor.FromHtml(usercolor);
                        }
                        detailsWorksheet.Range(row, 7, row, endCol).Value = "-";// prefill with dash if no data for the skus for current store

                        lastStore = currentStore;
                    }


                    int colIndex = 7;
                    foreach (DataRow titleProduct in dtDisplayProducts.Rows)
                    {


                        displaySKU = titleProduct["sku"]?.ToString() ?? string.Empty; //salesRow["skua"].ToString();
                        if (currentSKU == displaySKU)
                        {
                            colIndex = 7 + dtDisplayProducts.Rows.IndexOf(titleProduct);

                            string units = dtRow["listing_status"].ToString() + ' ' + dtRow["bottle_on_hand"].ToString();
                            if (dtRow["listing_status"].ToString() == "F") // green color
                            {
                                detailsWorksheet.Cell(row, colIndex).Style.Fill.BackgroundColor = XLColor.FromHtml("#C6EFCE");
                            }

                            detailsWorksheet.Cell(row, colIndex).Value = dtRow["listing_status"].ToString() + ' ' + dtRow["bottle_on_hand"].ToString();
                            break;
                        }
                        colIndex++;
                    }

                }

                detailsWorksheet.Columns().AdjustToContents();



                var usedRange = detailsWorksheet.RangeUsed();

                usedRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                usedRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;


                CreateSummarySheet(
                              workbook,
                              dtInventory,
                              dtDisplayProducts,
                              reportWeek,
                              reportDate);

                // Summary details

                var summarySheet = workbook.Worksheets.Add("Summary 2");
                row = 1;
                summarySheet.Cell(row, 1).Value = "LCBO store Distribution Summary";
                summarySheet.Cell(row, 1).Style.Font.Bold = true;
                summarySheet.Cell(row, 1).Style.Font.FontSize = 16;

                row++;
                summarySheet.Cell(row, 1).Value = $"Week {reportWeek} of 2026 - {reportDate:yyyy-MM-dd}";
                //"Week "+reportWeek+" of 2026 - " + reportDate.ToString("yyyy-MM-dd");

                // start table header
                row++;
                row++;

                summarySheet.Cell(row, 1).Value = "Sales Consultant";

                col = 2;
                // products sku header
                foreach (DataRow dr in dtDisplayProducts.Rows)
                {

                    var cell = summarySheet.Cell(row, col);
                    cell.Value = dr["product_name"].ToString();

                    col++;
                }

                endCol = col;
               

                // start data
                DataTable dtSummary = dalOnReports.Get_LCBO_Inventory_Store_Counts(reportDate);

                col = 1;
                row++;

                // Build a row per user and fill product columns with store_count
                var userNames = dtSummary.AsEnumerable()
                    .Select(r => r.Field<string>("first_name") ?? string.Empty)
                    .Distinct();

                foreach (var userName in userNames)
                {
                    // write user name in first column
                    summarySheet.Cell(row, 1).Value = userName;

                    // find all sku rows for this user
                    var rowsForUser = dtSummary.AsEnumerable()
                        .Where(r => (r.Field<string>("first_name") ?? string.Empty) == userName);

                    foreach (var urs in rowsForUser)
                    {
                        // display_index should point to the product column (starting at 2)
                        int displayIndex = 0;
                        try
                        {
                            displayIndex = Convert.ToInt32(urs["display_index"]);
                        }
                        catch
                        {
                            continue; // skip if display_index invalid
                        }

                        int productCol = 1 + displayIndex; // matches header generation above

                        //  summarySheet.Cell(row, productCol).Value = urs["store_count"].ToString();

                        var cell = summarySheet.Cell(row, productCol);

                        cell.Value = urs["store_count"] == DBNull.Value
                            ? 0
                            : Convert.ToInt32(urs["store_count"]);
                    }

                    row++;
                }

                // Calculate totals per product column using Excel SUM formula
                // dataStartRow is the first row where user data begins
                int dataStartRow = 5; // current row is first user row when loop started

                // After writing all users the variable 'row' points to the next empty row
                // so dataEndRow is row - 1
                int dataEndRow = dataStartRow + 3;

                // Place totals immediately after the last user row
                int totalRow = dataEndRow + 2;

                // Write the Total label in the first column
                summarySheet.Cell(totalRow, 1).Value = "Total";

                // Fill totals for each product column
                for ( i = 0; i < dtDisplayProducts.Rows.Count; i++)
                {
                    int productCol = 2 + i; // product columns start at column 2
                    string columnLetter = XLHelper.GetColumnLetterFromNumber(productCol);
                    // SUM from dataStartRow to dataEndRow for this product column
                    summarySheet.Cell(totalRow, productCol).FormulaA1 = $"SUM({columnLetter}{dataStartRow}:{columnLetter}{dataEndRow})";
                }

                summarySheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "ON Product Distribution server.xlsx");
                }
            }

        }

        private void CreateSummarySheet(
                             XLWorkbook workbook,
                             DataTable dtInventory,
                             DataTable dtDisplayProducts,
                             string reportWeek,
                             DateTime reportDate)
        {

            DAL_Reports dalOnReports = new DAL_Reports();

            // Summary details
            int row;
            var summarySheet = workbook.Worksheets.Add("Summary");
            row = 1;
            summarySheet.Cell(row, 1).Value = "LCBO store Distribution Summary";
            summarySheet.Cell(row, 1).Style.Font.Bold = true;
            summarySheet.Cell(row, 1).Style.Font.FontSize = 16;

            row++;
            summarySheet.Cell(row, 1).Value = $"Week {reportWeek} of 2026 - {reportDate:yyyy-MM-dd}";
            //"Week "+reportWeek+" of 2026 - " + reportDate.ToString("yyyy-MM-dd");

            // start table header
            row++;
            row++;

            summarySheet.Cell(row, 1).Value = "Sales Consultant";

            int col = 2;
            // products sku header
            foreach (DataRow dr in dtDisplayProducts.Rows)
            {

                var cell = summarySheet.Cell(row, col);
                cell.Value = dr["product_name"].ToString();

                col++;
            }

           int endCol = col;
          

            // start data
            DataTable dtSummary = dalOnReports.Get_LCBO_Inventory_Store_Counts(reportDate);

            col = 1;
            row++;

            // Build a row per user and fill product columns with store_count
            var userNames = dtSummary.AsEnumerable()
                .Select(r => r.Field<string>("first_name") ?? string.Empty)
                .Distinct();

            foreach (var userName in userNames)
            {
                // write user name in first column
                summarySheet.Cell(row, 1).Value = userName;

                // find all sku rows for this user
                var rowsForUser = dtSummary.AsEnumerable()
                    .Where(r => (r.Field<string>("first_name") ?? string.Empty) == userName);

                foreach (var urs in rowsForUser)
                {
                    // display_index should point to the product column (starting at 2)
                    int displayIndex = 0;
                    try
                    {
                        displayIndex = Convert.ToInt32(urs["display_index"]);
                    }
                    catch
                    {
                        continue; // skip if display_index invalid
                    }

                    int productCol = 1 + displayIndex; // matches header generation above

                    //  summarySheet.Cell(row, productCol).Value = urs["store_count"].ToString();

                    var cell = summarySheet.Cell(row, productCol);

                    cell.Value = urs["store_count"] == DBNull.Value
                        ? 0
                        : Convert.ToInt32(urs["store_count"]);
                }

                row++;
            }

            // Calculate totals per product column using Excel SUM formula
            // dataStartRow is the first row where user data begins
            int dataStartRow = 5; // current row is first user row when loop started

            // After writing all users the variable 'row' points to the next empty row
            // so dataEndRow is row - 1
            int dataEndRow = dataStartRow + 3;

            // Place totals immediately after the last user row
            int totalRow = dataEndRow + 2;

            // Write the Total label in the first column
            summarySheet.Cell(totalRow, 1).Value = "Total";

            // Fill totals for each product column
            for (int i = 0; i < dtDisplayProducts.Rows.Count; i++)
            {
                int productCol = 2 + i; // product columns start at column 2
                string columnLetter = XLHelper.GetColumnLetterFromNumber(productCol);
                // SUM from dataStartRow to dataEndRow for this product column
                summarySheet.Cell(totalRow, productCol).FormulaA1 = $"SUM({columnLetter}{dataStartRow}:{columnLetter}{dataEndRow})";
            }

            summarySheet.Columns().AdjustToContents();
        }
    }
}
