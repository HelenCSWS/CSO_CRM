using ClosedXML.Excel;
using CSO_MVC.CSHelpers;
using CSO_MVC.DAL;

using System.Data;
using System.IO.Compression;
using System.Net;
using CSO_MVC.Models;

namespace CSO_MVC.BAL
{
    public class BAL_ON_Reports
    {
        public void CreateLCBOInventoryDetialsSheet(XLWorkbook workbook,
                                                    DataTable dtInventory,
                                                    DataTable dtDisplayProducts)
        {

            var detailsWorksheet = workbook.Worksheets.Add("LCBO Products Distribution");

            //detailsWorksheet.Style.Font.FontName = "Aptos Narrow";  // font for whole sheet
            //detailsWorksheet.Style.Font.FontSize = 9;
            //detailsWorksheet.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            //detailsWorksheet.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

            detailsWorksheet.Style.Font.SetFontSize(9)
                            .Font.SetFontName("Aptos Narrow")
                            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                            .Alignment.SetVertical(XLAlignmentVerticalValues.Center);

            // entire sheet Center align horizontally and vertically in row 1
            detailsWorksheet.ShowGridLines = false;

            int endCol = 7 + dtDisplayProducts.Rows.Count - 1;


            int row = 2;

            detailsWorksheet.Cell(row, 1).SetValue("ONTARIO PRODUCT DISTRIBUTION")
                                         .Style.Font.SetFontSize(24);
                        
            detailsWorksheet.Range(row, 1, row, 6).Merge();
            detailsWorksheet.Row(2).Height = 130;
          //  detailsWorksheet.Range(row, 7, row, endCol).Style.Font.Bold = true;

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

            detailsWorksheet.Row(3).Style.Font.SetBold(true)
                                         .Font.SetFontSize(10);
                                         
            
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

            usedRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                           .Border.SetInsideBorder(XLBorderStyleValues.Thin);       



            // Summary details


        }

        public void CreateInventoryDetialsSheet(XLWorkbook workbook,
    DataTable dtInventory,
    DataTable dtDisplayProducts,
    int province_id =5)
        {

            string work_sheet_name = "LCBO Products Distribution";
            string report_title = "ONTARIO PRODUCT DISTRIBUTION ";
            var sheet_pre_headers = new string[] { "Store", "Dist", "Class", "Address", "City", "Sales Rep" };

            int product_start_col = 7;
            bool isWrapText = false;
           
            if(province_id==3)
            {
                work_sheet_name = "MBLL Products Distribution";
                report_title = "Manitoba PRODUCT DISTRIBUTION ";
                sheet_pre_headers = new string[] { "Store",  "Address", "City"};
                product_start_col = 4;
                isWrapText = true;
            }

            var detailsWorksheet = workbook.Worksheets.Add(work_sheet_name);
            detailsWorksheet.SetShowGridLines(false)
                            .Style.Font.SetFontName("Aptos Narrow")
                                 .Font.SetFontSize(9)
                                 .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                                 .Alignment.SetVertical(XLAlignmentVerticalValues.Center);

            int endCol = product_start_col + dtDisplayProducts.Rows.Count - 1;


            int row = 2;

            detailsWorksheet.Cell(row, 1).SetValue(report_title)
                                        .Style.Font.SetFontSize(24)
                                         .Alignment.SetWrapText(isWrapText);

            detailsWorksheet.Range(row, 1, row, product_start_col-1).Merge();


            detailsWorksheet.Row(2).Height = 150;
            // worksheet.Row(2).Style.Font.Bold = true;

            detailsWorksheet.Range(row, product_start_col, row, endCol).Style.Font.Bold = true;



            row = 2;

            int col = product_start_col;

            // display products on for header
            foreach (DataRow dr in dtDisplayProducts.Rows)
            {

                var cell = detailsWorksheet.Cell(row, col);
                cell.Value = dr["product_name"].ToString();

                // Rotate text vertically
                cell.Style.Alignment.TextRotation = 90;

                col++;
            }
            detailsWorksheet.Range(row, product_start_col, row, endCol).Style.Font.Bold = true;

            // sub header
            row = 3;

            detailsWorksheet.Row(3).Height = 50;

            detailsWorksheet.Row(3).Style.Font.SetBold(true)
                                         .Font.SetFontSize(10);
            detailsWorksheet.Range(row, 1, row, product_start_col-1).Style.Fill.BackgroundColor = XLColor.FromHtml("#A6C9EC");

           
            int i = 0;


            for (i = 0; i < sheet_pre_headers.Length; i++) detailsWorksheet.Cell(row, i + 1).Value = sheet_pre_headers[i];

            // Apply filter to header row
            detailsWorksheet.Range(row, 1, row, endCol).SetAutoFilter();
            //products sku
            col = product_start_col;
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
                // Rotate text vertically
                cell.Style.NumberFormat.SetFormat("@")
                          .Alignment.SetTextRotation(90);

                col++;
            }

           // row++;
            // Distribution Details
            string currentSKU = "";
            string displaySKU = "";
            string currentStore = "";
            string lastStore = "";
            
            foreach (DataRow dtRow in dtInventory.Rows)
            {
                col = 1;
                currentStore = dtRow["licensee_number"]?.ToString() ?? string.Empty; //salesRow["skua"].ToString();
                if(currentStore==string.Empty)
                {
                    continue;
                }
                
                currentSKU = dtRow["sku"]?.ToString() ?? string.Empty; //salesRow["skua"].ToString();
                if (currentStore != lastStore)
                {
                    row++;

                    detailsWorksheet.Row(row).Height = 24;

                    if (long.TryParse(dtRow["licensee_number"].ToString(), out long lic_number))
                    {
                        detailsWorksheet.Cell(row, col).Value = lic_number;
                    }
                    else
                    {
                        // Fallback to string if it contains letters
                        detailsWorksheet.Cell(row, 1).Value = dtRow["licensee_number"].ToString();
                    }

                    if (province_id == 5) // ontariao
                    {
                        col++;
                        if (long.TryParse(dtRow["dist"].ToString(), out long dist))
                        {
                            detailsWorksheet.Cell(row, col).Value = dist;
                        }
                        else
                        {
                            // Fallback to string if it contains letters
                            detailsWorksheet.Cell(row, col).Value = dtRow["dist"].ToString();
                            detailsWorksheet.Cell(row, 6).Value = dtRow["first_name"].ToString();
                        }
                        col++;
                        detailsWorksheet.Cell(row, col).Value = dtRow["class"].ToString();
                    }

                    col++;
                    detailsWorksheet.Cell(row, col).Value = dtRow["address"].ToString();
                    col++;
                    detailsWorksheet.Cell(row, col).Value = dtRow["city"].ToString();

                    if (province_id == 5) // ontariao
                    { 
                        string usercolor = dtRow["user_color"].ToString();
                        if (usercolor != null && usercolor != "")
                        {
                            usercolor = "#" + usercolor;

                            detailsWorksheet.Cell(row, product_start_col-1).Style.Fill.BackgroundColor = XLColor.FromHtml(usercolor);
                        }
                        detailsWorksheet.Range(row, product_start_col, row, endCol).Value = "-";// prefill with dash if no data for the skus for current store
                    }
                    lastStore = currentStore;
                }


                int colIndex = province_id;
                string units = "";
                foreach (DataRow titleProduct in dtDisplayProducts.Rows)
                {


                    displaySKU = titleProduct["sku"]?.ToString() ?? string.Empty; //salesRow["skua"].ToString();
                    if (currentSKU == displaySKU)
                    {
                        colIndex = product_start_col + dtDisplayProducts.Rows.IndexOf(titleProduct);

                        if (province_id == 5)
                        {
                             units = dtRow["listing_status"].ToString() + ' ' + dtRow["bottle_on_hand"].ToString();
                            if (dtRow["listing_status"].ToString() == "F") // green color
                            {
                                detailsWorksheet.Cell(row, colIndex).Style.Fill.BackgroundColor = XLColor.FromHtml("#C6EFCE");
                            }

                            detailsWorksheet.Cell(row, colIndex).Value = dtRow["listing_status"].ToString() + ' ' + dtRow["bottle_on_hand"].ToString();
                        }
                        else
                        {
                            //detailsWorksheet.Cell(row, colIndex).Value = dtRow["bottle_on_hand"].ToString();
                            detailsWorksheet.Cell(row, colIndex).Value =
                                                 dtRow["bottle_on_hand"] == DBNull.Value
                                                     ? 0
                                                     : Convert.ToInt32(dtRow["bottle_on_hand"]);

                        }
                        break;
                    }
                    colIndex++;
                }

            }

            detailsWorksheet.Columns().AdjustToContents();

            var usedRange = detailsWorksheet.RangeUsed();

            usedRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                            .Border.SetInsideBorder(XLBorderStyleValues.Thin);


            // Summary details


        }
        public void CreateSummarySheet(
                          XLWorkbook workbook,
                          DataTable dtInventory,
                          DataTable dtDisplayProducts,
                          DateTime reportDate,
                          bool ishistory=false)
        {
            DAL_Reports dalOnReports = new DAL_Reports();
            DataTable reportDateInfo = dalOnReports.Get_LCBO_Fiscal_Week(reportDate);
            string reportWeek = reportDateInfo.Rows.Count > 0 ? reportDateInfo.Rows[0]["week"].ToString(): "";

            // Summary details
            int row;
            var summarySheet = workbook.Worksheets.Add("Summary");
            row = 1;
            summarySheet.Cell(row, 1).SetValue("LCBO Store Distribution Summary")
                                    .Style.Font.SetBold(true)
                                          .Font.SetFontSize(16);
            

            row++;
            summarySheet.Cell(row, 1).Value = $"Week {reportWeek} of 2026 ( {reportDate:MMMM d,yyyy} )";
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
            int dataStartRow = 5; // current row is first user row when loop started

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

        public void CreateLCBOSummaryHistorySheet(
                         XLWorkbook workbook,
                         DataTable dtInventory,
                         DataTable dtDisplayProducts,

                         DateTime reportDate,
                         bool ishistory = false)
        {
            DAL_Reports _dalONReports = new DAL_Reports();
            //DataTable reportDateInfo = dalOnReports.Get_LCBO_Fiscal_Week(reportDate);
            string reportWeek = "";

           // DataTable reportWeeks = _dalONReports.Get_LCBO_Report_Weeks(reportDate);

            DataTable reportWeeks = _dalONReports.Get_Inventory_Report_Weeks(reportDate, 5);
            // Summary details
            int row=1;
            int col = 1;
            int endCol = 1;
            var summarySheet = workbook.Worksheets.Add("Summary");

                summarySheet.SetShowGridLines(false)
                            .Style.Font.SetFontName("Aptos Narrow")
                                    .Font.SetFontSize(11)
                                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                                    .Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                
            summarySheet.Cell(row, 1).SetValue("LCBO Store Distribution Summary")
                                        .Style.Font.SetBold(true)
                                              .Font.SetFontSize(20);

           
            summarySheet.Range(row, 1, row, 6).Merge();
            summarySheet.Row(row).Height = 38;

            summarySheet.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

            foreach (DataRow rpDT in reportWeeks.Rows)
            {

                DateTime currentReportDate = Convert.ToDateTime(rpDT["import_date"]);

                reportWeek = rpDT["fiscal_week"].ToString();

                row++;
                summarySheet.Cell(row, 1).Value =
                    $"Week {reportWeek.Substring(4,2)} of {reportWeek.Substring(0, 4)} ( {currentReportDate:MMMM d, yyyy} )";

                summarySheet.Cell(row, 1).Style.Font.Bold = true;
                summarySheet.Row(row).Height = 30;
                summarySheet.Cell(row, 1).Style.Font.FontSize = 11;
                summarySheet.Cell(row, 1).Style.Font.Italic = true;
                summarySheet.Cell(row, 1).Style.Font.FontColor = XLColor.FromHtml("#C00000");
                summarySheet.Range(row, 1, row, 6).Merge();
                summarySheet.Range(row, 1, row, 6).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left)
                                                        .Alignment.SetVertical(XLAlignmentVerticalValues.Bottom);

                // start table headerS
                row++;
                
                summarySheet.Cell(row, 1).Value = "Sales Consultant";

                int sumStartRow = 5; // current row is first user row when loop started

                int sumEndRow = sumStartRow + 3;
                // products sku header
                col = 2;
                foreach (DataRow dr in dtDisplayProducts.Rows)
                {
                    var cell = summarySheet.Cell(row, col);
                    cell.Value = dr["product_name"].ToString();
                    col++;
                }

                endCol = col;

                var tableRange = summarySheet.Range(row, 1, row, endCol-1);
                tableRange.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#DCE6F1"))
                                .Font.SetBold(true)
                                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                                .Border.SetOutsideBorderColor(XLColor.White);
                
                //tableRange.Style.Font.Bold = true;
                //tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin; 
                //tableRange.Style.Border.OutsideBorderColor = XLColor.White;



                DataTable dtSummary = _dalONReports.Get_LCBO_Inventory_Store_Counts_by_week(reportWeek);

                col = 1;
                row++;

                // Build a row per user and fill product columns with store_count
                var userNames = dtSummary.AsEnumerable()
                    .Select(r => r.Field<string>("first_name") ?? string.Empty)
                    .Distinct();

                sumStartRow = row;
                foreach (var userName in userNames)
                {
                    // write user name in first column
                    summarySheet.Cell(row, 1).Value = userName;

                    summarySheet.Cell(row, 1).Style.Font.Bold = true;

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

                    tableRange = summarySheet.Range(row, 1, row, endCol-1);
                    tableRange.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#F2F2F2"))
                                    .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                                    .Border.SetOutsideBorderColor(XLColor.White);
                    row++;
                }
                
                sumEndRow = row-1;
                // Place totals immediately after the last user row
                int totalRow = sumEndRow + 2;

                // Write the Total label in the first column
                summarySheet.Cell(totalRow, 1).Value = "Total";

                // Fill totals for each product column
                for (int i = 0; i < dtDisplayProducts.Rows.Count; i++)
                {
                    int productCol = 2 + i; // product columns start at column 2
                    string columnLetter = XLHelper.GetColumnLetterFromNumber(productCol);
                    // SUM from dataStartRow to dataEndRow for this product column
                    summarySheet.Cell(totalRow, productCol).FormulaA1 = $"SUM({columnLetter}{sumStartRow}:{columnLetter}{sumEndRow})";                  
                }

                tableRange = summarySheet.Range(totalRow, 1, totalRow, endCol-1);
                //tableRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#DCE6F1");
                //tableRange.Style.Font.Bold = true;
                //tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                //tableRange.Style.Border.OutsideBorderColor = XLColor.White;

                tableRange.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#DCE6F1"))
                                .Font.SetBold(true)
                                   .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                                   .Border.SetOutsideBorderColor(XLColor.White);

                row = totalRow+1;

                summarySheet.Columns(1, endCol).Width = 18;
                //  summarySheet.Columns().AdjustToContents();

            }


            
        }

        public void CreateSummaryHistorySheet(
                         XLWorkbook workbook,
                         DataTable dtInventory,
                         DataTable dtDisplayProducts,

                         DateTime reportDate,

                         int province_id=5)
        {
            DAL_Reports _dalONReports = new DAL_Reports();
            //DataTable reportDateInfo = dalOnReports.Get_LCBO_Fiscal_Week(reportDate);
            string reportWeek = "";

            DataTable reportWeeks = null;
        
            reportWeeks = _dalONReports.Get_Inventory_Report_Weeks(reportDate, province_id);
            // Summary details
            int row = 1;
            int col = 1;
            int endCol = 1;

            var summarySheet = workbook.Worksheets.Add("Summary");

            summarySheet.Columns().AdjustToContents();

            summarySheet.SetShowGridLines(false)
                        .Style.Font.SetFontName("Aptos Narrow")
                              .Font.SetFontSize(11)
                              .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                              .Alignment.SetVertical(XLAlignmentVerticalValues.Center);

            
            string sHeader = "LCBO Store Distribution Summary";

            if(province_id==3)//MB
            {
                sHeader = "MBLL Store Distribution Summary";
                summarySheet.Cell(row, 1).Style.Alignment.SetWrapText(true);
            }

            summarySheet.Cell(row, 1).SetValue(sHeader)
                                    .Style.Font.SetBold(true)
                                    .Font.SetFontSize(20)
                                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);




            summarySheet.Range(row, 1, row, 6).Merge(); // merge for header text so 6 is fine
            summarySheet.Row(row).Height = 38;

           // summarySheet.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;



            foreach (DataRow rpDT in reportWeeks.Rows)
            {

                DateTime currentReportDate = Convert.ToDateTime(rpDT["import_date"]);

                if (province_id == 5)
                {
                    reportWeek = rpDT["fiscal_week"].ToString();
                }
                else if(province_id==3)
                {
                    reportWeek = rpDT["year_week"].ToString();
                }

                row++;

                summarySheet.Cell(row, 1).Value =
                    $"Week {reportWeek.Substring(4, 2)} of {reportWeek.Substring(0, 4)} ( {currentReportDate:MMMM d, yyyy} )";

                
                summarySheet.Row(row).Height = 30;
                //summarySheet.Cell(row, 1).Style.Font.Bold = true;
                //summarySheet.Cell(row, 1).Style.Font.FontSize = 11;
                //summarySheet.Cell(row, 1).Style.Font.Italic = true;
                //summarySheet.Cell(row, 1).Style.Font.FontColor = XLColor.FromHtml("#C00000");

                summarySheet.Cell(row, 1).Style.Font.SetBold(true)
                                               .Font.SetFontSize(11)
                                               .Font.SetItalic(true)
                                               .Font.SetFontColor(XLColor.FromHtml("#C00000"));

                summarySheet.Range(row, 1, row, 6).Merge()
                                                .Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left)
                                                        .Alignment.SetVertical(XLAlignmentVerticalValues.Bottom);
                

                // start table header
                row++;

                if (province_id == 5)
                {
                    summarySheet.Cell(row, 1).Value = "Sales Consultant";
                }
                else if (province_id == 3)
                {
                    summarySheet.Cell(row, 1).Value = "";
                }
                    int sumStartRow = 5; // current row is first user row when loop started

                int sumEndRow = sumStartRow + 3;
                // products sku header
                col = 2;
                foreach (DataRow dr in dtDisplayProducts.Rows)
                {
                    var cell = summarySheet.Cell(row, col);
                    cell.Value = dr["product_name"].ToString();
                    col++;
                }

                endCol = col;

                var tableRange = summarySheet.Range(row, 1, row, endCol - 1);
                tableRange.Style.Alignment.SetWrapText(true) //WrapText = true;
                                .Fill.SetBackgroundColor(XLColor.FromHtml("#DCE6F1"))
                                .Font.SetBold(true)
                                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                                .Border.SetOutsideBorderColor(XLColor.White);

                //tableRange.Style.Fill.BackgroundColor = ;
                //tableRange.Style.Font.Bold = true;
                //tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                //tableRange.Style.Border.OutsideBorderColor = XLColor.White;
               


                DataTable dtSummary = _dalONReports.Get_MBL_Inventory_Store_Counts_by_week(reportWeek);

                col = 1;
                row++;

              
                sumStartRow = row;
                    // write user name in first column
                    summarySheet.Cell(row, 1).SetValue("MBLL Store Count")

                                            .Style.Font.SetBold(true);

                // find all sku rows for this user
                int count = dtSummary.Rows.Count;

                    //foreach (var urs in rowsForUser)
                    foreach (DataRow dtRow in dtSummary.Rows)
                    {
                        // display_index should point to the product column (starting at 2)
                        int displayIndex = 0;
                        try
                        {
                            displayIndex = Convert.ToInt32(dtRow["display_index"]);
                        }
                        catch
                        {
                            continue; // skip if display_index invalid 
                        }

                        int productCol = 1 + displayIndex; // matches header generation above

                        //  summarySheet.Cell(row, productCol).Value = urs["store_count"].ToString();

                        var cell = summarySheet.Cell(row, productCol);

                        cell.Value = dtRow["store_count"] == DBNull.Value
                            ? 0
                            : Convert.ToInt32(dtRow["store_count"]);
                    }

                    tableRange = summarySheet.Range(row, 1, row, endCol - 1);
                    //tableRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
                    //tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    //tableRange.Style.Border.OutsideBorderColor = XLColor.White;

                tableRange.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#F2F2F2"))
                                .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                                .Border.SetBottomBorderColor(XLColor.White);

            row++;
                
                sumEndRow = row - 1;
                // Place totals immediately after the last user row
                int totalRow = sumEndRow + 2;

                // Write the Total label in the first column
                row = totalRow + 1;

                summarySheet.Columns(1, endCol).Width = 18;
                

            }

        }

        public void CreateFiscoCalendarSheet(XLWorkbook workbook)
        {
            var summarySheet = workbook.Worksheets.Add("Fiscal Calendar");

            string imageUrl = "https://crm.christopherstewart.com/Resources/ON/LCBO_Fiscal_2026_2027.jpg";

            try
            {
                using (var webClient = new WebClient())
                {
                    byte[] imageBytes = webClient.DownloadData(imageUrl);

                    using (var stream = new MemoryStream(imageBytes))
                    {
                        var picture = summarySheet.AddPicture(stream)
                                                  .MoveTo(summarySheet.Cell("B2"));

                        picture.Width = 583;
                        picture.Height = 895;
                    }
                }
            }
            catch (Exception ex)
            {
                // Log the error if desired
                // Logger.LogWarning(ex, "Unable to load fiscal calendar image.");

                // Leave the worksheet empty
            }

            summarySheet.Columns().AdjustToContents();
        }

        public (string Error, NewCustomerProductResult? NewItems) ProcessSingle_LCBO_Sales_File(IFormFile file)
        {
            Stream? datFileStream = null;
            string? datFileName = null;

            try
            {
                // Check file extension - must be .dat or .zip
                bool isZip = file.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
                bool isDat = file.FileName.EndsWith(".dat", StringComparison.OrdinalIgnoreCase);

                if (!isZip && !isDat)
                {
                    return ("Please upload a correct .dat file.", null);
                }

                if (isZip)
                {
                    // Handle zip file
                    using (var zipArchive = new ZipArchive(file.OpenReadStream(), ZipArchiveMode.Read))
                    {
                        // Find .dat file in the zip
                        var datEntry = zipArchive.Entries.FirstOrDefault(e => e.Name.EndsWith(".dat", StringComparison.OrdinalIgnoreCase));

                        if (datEntry == null)
                        {
                            return ("Please upload a correct .dat file.", new NewCustomerProductResult());
                        }

                        // Extract .dat file to memory stream
                        datFileStream = new MemoryStream();
                        using (var entryStream = datEntry.Open())
                        {
                            entryStream.CopyTo(datFileStream);
                            datFileStream.Position = 0;
                        }
                        datFileName = datEntry.Name;
                    }
                }
                else if (isDat)
                {
                    // Direct .dat file
                    datFileStream = new MemoryStream();
                    file.OpenReadStream().CopyTo(datFileStream);
                    datFileStream.Position = 0;
                    datFileName = file.FileName;
                }

                // Parse the .dat file
                var parsedRows = new List<ONLCBOData>();

                using (var reader = new StreamReader(datFileStream))
                {
                    string? line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Length < 89) continue;

                        string currentAgentCode = line.Substring(55, 4).Trim();

                        // Validate currentAgentCode is numeric
                        if (!int.TryParse(currentAgentCode, out _))
                        {
                            return ("Please upload a correct .dat file.", null);
                        }

                        if (currentAgentCode == "1019")
                        {
                            // Try parse numeric fields safely
                            try
                            {
                                var record = new ONLCBOData
                                {
                                    licensee_number = line.Substring(0, 8).TrimStart('0'),
                                    SKU = line.Substring(8, 7).TrimStart('0'),
                                    product_name = line.Substring(15, 17).Trim(),
                                    SetSubsetCode = line.Substring(32, 6),
                                    SetSubsetName = line.Substring(38, 17).Trim(),
                                    AgentCode = int.Parse(currentAgentCode),
                                    AgentName = line.Substring(59, 13).Trim(),
                                    units_sold = int.Parse(line.Substring(72, 7)),
                                    parent_licensee_number = line.Substring(79, 4),
                                    year_week = line.Substring(83, 6)
                                };

                                parsedRows.Add(record);
                            }
                            catch
                            {
                                return ("Please upload a correct .dat file.", null);
                            }
                        }
                    }
                }

                // If validation passed and we have parsed rows, insert to temp and import
                if (parsedRows.Count > 0)
                {
                    DAL_Sales dal = new DAL_Sales();
                    dal.clearSaleTemp(); // clear temp table before inserting new data

                    foreach (var r in parsedRows)
                    {
                        dal.Insert_To_SalesTemp(r);
                    }

                    var newItems = dal.importONLCBOSalesFromTemp(); // Move data from temp to ssds_sale_on table and get new customers/products

                    return (null, newItems); // Success with results
                }
                else
                {
                    // No valid parsed rows
                    return ("Please upload a correct .dat file.", null);
                }
            }
            catch (Exception ex)
            {
                return ("Please upload a correct .dat file.", null);
            }
            finally
            {
                datFileStream?.Dispose();
            }
        }

    }
}

