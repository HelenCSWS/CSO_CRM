using ClosedXML.Excel;
using CSO_MVC.DAL;
using CSO_MVC.Models;
using System.Data;
using System.Globalization;

namespace CSO_MVC.BAL_EXCEL
{
    public class excelTeamSalesSummeryReports
    {
        private readonly dal_ssdsSales _dal = new dal_ssdsSales();

        private static readonly double[] ColWidths =
            { 20.14, 33.71, 13, 13, 13, 13, 13, 13, 13, 13, 13, 13 };

        private const string CurrFmt = @"$#,##0.00;[Red]-$#,##0.00";

        // ═══════════════════════════════════════════════════════════
        //  Public entry point – returns .xlsx bytes for download
        // ═══════════════════════════════════════════════════════════
        public byte[] GenerateReport(int saleMonth, int saleYear,
            int commissionTypeID, int provinceId)
        {
            string storeType = commissionTypeID switch
            {
                1 => "All Stores",
                2 => "BCLDB",
                3 => "BCLDB and All Stores",
                4 => "Alberta Stores",
                _ => ""
            };

            string monthName = CultureInfo.CurrentCulture
                .DateTimeFormat.GetMonthName(saleMonth);

            using var workbook = new XLWorkbook();

            // ── Collect users ──
            var users = new List<(int userId, string userName)>();
            using (var reader = _dal.getUsersByCommissionType(
                       saleMonth, saleYear, commissionTypeID))
            {
                while (reader.Read())
                    users.Add((reader.GetInt32("user_id"),
                               reader.GetString("user_name")));
            }

            // ── Per-user worksheets ──
            foreach (var (userId, userName) in users)
            {
                var reportData = _dal.GetSalesReport(
                    saleMonth, saleYear, userId, -1, 2);
                if (reportData == null) continue;

                var ws = workbook.Worksheets.Add(
                    SafeSheetName(userName, workbook));
                SetColumnWidths(ws);

                DataTable targetInfo;
                using (var reader = _dal.getTargetCommissionLeveInfo(
                           saleMonth, saleYear, userId))
                {
                    targetInfo = new DataTable();
                    targetInfo.Load(reader);
                }

                int row = 1;
                string titleText =
                    $"{userName}, {monthName} - {saleYear} " +
                    $"Sales Summary Report ({storeType})";
                WriteTitle(ws, ref row, titleText);
                row++; // blank row

                WriteSalesData(ws, ref row, reportData.SalesDetails);
                WriteCommissionData(ws, ref row, reportData,
                    commissionTypeID, targetInfo);
            }

            // ── Special worksheets ──
            for (int i = 1; i <= 5; i++)
            {
                var specialData = _dal.GetSpecialSalesReport(
                    saleMonth, saleYear, i, provinceId, 2);
                if (specialData == null ||
                    specialData.SummaryDetails.Rows.Count == 0)
                    continue;

                if (i == 1)
                {
                    if (commissionTypeID != 2 && commissionTypeID != 3)
                        GenerateSpecialSheet(workbook, i, specialData,
                            saleMonth, saleYear, commissionTypeID);
                    if (provinceId == 1) break;
                }
                else if (provinceId == 2)
                {
                    GenerateSpecialSheet(workbook, i, specialData,
                        saleMonth, saleYear, commissionTypeID);
                }
            }

            if (workbook.Worksheets.Count == 0)
                workbook.Worksheets.Add("No Data");

            using var ms = new MemoryStream();
            workbook.SaveAs(ms);
            return ms.ToArray();
        }

        // ═══════════════════════════════════════════════════════════
        //  Special Sheet  (Not Assigned, Samples, NWT, etc.)
        // ═══════════════════════════════════════════════════════════
        private void GenerateSpecialSheet(XLWorkbook workbook,
            int sheetType, SalesReportData reportData,
            int saleMonth, int saleYear, int commissionTypeID)
        {
            string sheetName = sheetType switch
            {
                1 => "Not Assigned",
                2 => "Samples",
                3 => "NWT Liquor Commission",
                4 => "Saskatchewan Liquor Board",
                5 => "Yukon Liquor Corp",
                _ => $"Sheet{sheetType}"
            };
            string monthName = CultureInfo.CurrentCulture
                .DateTimeFormat.GetMonthName(saleMonth);

            var ws = workbook.Worksheets.Add(
                SafeSheetName(sheetName, workbook));
            SetColumnWidths(ws);

            int row = 1;
            WriteTitle(ws, ref row,
                $"{sheetName}, {monthName}-{saleYear} Sales Summary Report");

            WriteSalesData(ws, ref row, reportData.SalesDetails);
            row++;

            WriteCommissionColumnHeaders(ws, ref row, 4);

            if (reportData.SummaryDetails.Rows.Count > 0)
            {
                var s = reportData.SummaryDetails.Rows[0];
                decimal totalIntProfit = Dec(s, "total_profit");
                decimal totalIntCases = Dec(s, "total_cases");
                decimal rowWH = Dec(s, "total_sales");
                decimal rowRT = Dec(s, "total_retail");
                decimal realCases = reportData.SummaryRealCases.Rows.Count > 0
                    ? Dec(reportData.SummaryRealCases.Rows[0],
                          "total_international_real_cases")
                    : 0;

                SetBoldLeft(ws, row, 6, "Total Inter profit:");
                SetCurr(ws, row, 7, totalIntProfit);
                SetBoldLeft(ws, row, 8, "Total Inter sold:");
                SetNumDecimal(ws, row, 9, totalIntCases); // <-- decimal
                SetNumDecimal(ws, row, 10, realCases); // <-- decimal
                SetCurr(ws, row, 11, rowWH);
                SetCurr(ws, row, 12, rowRT);
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  Title row  (black bg, white text, merged A–C)
        // ═══════════════════════════════════════════════════════════
        private static void WriteTitle(IXLWorksheet ws,
            ref int row, string titleText)
        {
            var cell = ws.Cell(row, 1);
            cell.Value = titleText;
            cell.Style.Font.FontName = "Arial";
            cell.Style.Font.FontSize = 10;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.Black;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Left;
            cell.Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;
            ws.Range(row, 1, row, 3).Merge();
            row++;
        }

        // ═══════════════════════════════════════════════════════════
        //  Sales Data  (customer groups → wine detail rows)
        // ═══════════════════════════════════════════════════════════
        private void WriteSalesData(IXLWorksheet ws,
            ref int row, DataTable salesDetails)
        {
            int customerId = 0;
            bool firstRow = true;
            decimal totalBottles = 0, totalProfit = 0, totalCases = 0;
            decimal totalRLCases = 0, totalSales = 0, totalRTSales = 0;

            foreach (DataRow sale in salesDetails.Rows)
            {
                int saleCustomerId = Convert.ToInt32(sale["customer_id"]);

                if (customerId != saleCustomerId)
                {
                    customerId = saleCustomerId;

                    if (!firstRow)
                    {
                        WriteCustomerTotals(ws, ref row,
                            totalBottles, totalProfit, totalCases,
                            totalRLCases, totalSales, totalRTSales);
                        row++; // blank row after totals
                        totalBottles = 0; totalProfit = 0; totalCases = 0;
                        totalRLCases = 0; totalSales = 0; totalRTSales = 0;
                    }

                    row++; // blank row before customer

                    // Customer column headers
                    WriteColumnHeaders(ws, ref row, 1);

                    // Customer data row
                    string address = ToTitleCase(
                        sale["address"]?.ToString() ?? "");
                    if (address.StartsWith("-"))
                        address = address.Length > 2 ? address[2..] : "";

                    SetLeft(ws, row, 1, sale["licensee_no"]?.ToString() ?? "");
                    SetLeft(ws, row, 2,
                        ToTitleCase(sale["customer_name"]?.ToString() ?? ""));
                    SetLeft(ws, row, 3,
                        sale["license_name"]?.ToString() ?? "");
                    SetLeft(ws, row, 4,
                        ToTitleCase(sale["city"]?.ToString() ?? ""));
                    SetLeft(ws, row, 5, address);
                    row++;

                    // Wine column headers
                    WriteColumnHeaders(ws, ref row, 2);
                    firstRow = false;
                }

                // Accumulate totals
                totalBottles += Dec(sale, "bottles_sold");
                totalProfit += Dec(sale, "total_profit");
                totalCases += Dec(sale, "cases_sold");
                totalRLCases += Dec(sale, "cases");
                totalSales += Dec(sale, "total_sales");
                totalRTSales += Dec(sale, "rt_sales");

                // Wine detail row
                SetLeft(ws, row, 1, sale["SKUA"]?.ToString() ?? "");
                SetLeft(ws, row, 2,
                    ToTitleCase(sale["wine_name"]?.ToString() ?? ""));
                SetLeft(ws, row, 3, sale["liters"]?.ToString() ?? "");
                SetLeft(ws, row, 4, sale["type"]?.ToString() ?? "");
                SetLeft(ws, row, 5,
                    ToTitleCase(sale["country"]?.ToString() ?? ""));
                SetNum(ws, row, 6, Dec(sale, "bottles_sold"));
                SetCurr(ws, row, 7, Dec(sale, "profit_per_bottle"));
                SetCurr(ws, row, 8, Dec(sale, "total_profit"));
                SetNumDecimal(ws, row, 9, Dec(sale, "cases_sold")); // <-- decimal
                SetNumDecimal(ws, row, 10, Dec(sale, "cases")); // <-- decimal
                SetCurr(ws, row, 11, Dec(sale, "total_sales"));
                SetCurr(ws, row, 12, Dec(sale, "rt_sales"));
                row++;
            }

            // Final customer totals
            if (!firstRow)
            {
                WriteCustomerTotals(ws, ref row,
                    totalBottles, totalProfit, totalCases,
                    totalRLCases, totalSales, totalRTSales);
            }
            row++;
        }

        private static void WriteCustomerTotals(IXLWorksheet ws,
            ref int row, decimal totalBottles, decimal totalProfit,
            decimal totalCases, decimal totalRLCases,
            decimal totalSales, decimal totalRTSales)
        {
            for (int c = 1; c <= 4; c++)
                SetTopBorder(ws, row, c, "");

            SetTopBorderBoldNumDecimal(ws, row, 5, 0); // label cell, keep as 0
            SetTopBorderBoldNumDecimal(ws, row, 6, totalBottles);
            SetTopBorder(ws, row, 7, "");
            SetTopBorderBoldCurr(ws, row, 8, totalProfit);
            SetTopBorderBoldNumDecimal(ws, row, 9, totalCases);
            SetTopBorderBoldNumDecimal(ws, row, 10, totalRLCases);
            SetTopBorderBoldCurr(ws, row, 11, totalSales);
            SetTopBorderBoldCurr(ws, row, 12, totalRTSales);

            // Red font for totals (matching PHP)
            for (int c = 5; c <= 12; c++)
                ws.Cell(row, c).Style.Font.FontColor = XLColor.Red;
        }

        // ═══════════════════════════════════════════════════════════
        //  Commission Data  (details A–E, summary F–L)
        // ═══════════════════════════════════════════════════════════
        private void WriteCommissionData(IXLWorksheet ws,
            ref int row, SalesReportData reportData,
            int commissionTypeID, DataTable targetInfo)
        {
            row++;
            WriteCommissionColumnHeaders(ws, ref row, commissionTypeID);

            // Save starting row – summary (cols F–L) is written
            // side-by-side with commission details (cols A–E)
            int startRow = row;

            // ── Commission detail rows (cols A–E) ──
            decimal totalBonus = 0;
            decimal bonus = 0;
            if (reportData.CommissionDetails != null)
            {
                int nIndex = 0;
                foreach (DataRow comm in reportData.CommissionDetails.Rows)
                {
                    if (commissionTypeID > 1)
                    {
                        bonus = Dec(comm, "bonus");
                        if (commissionTypeID == 4)
                        {
                            SetCurr(ws, row, 1, Dec(comm, "target_price"));
                            SetNumDecimal(ws, row, 2, Dec(comm, "total_cases")); // <-- decimal
                            SetCurr(ws, row, 4, bonus);
                        }
                        else
                        {
                            SetCurr(ws, row, 1, Dec(comm, "target_price"));
                            SetCurr(ws, row, 2, Dec(comm, "total_sales"));
                            SetCurr(ws, row, 4, bonus);
                        }
                        row++;
                    }
                    else if (commissionTypeID == 1 && nIndex > 0)
                    {
                        bonus = Dec(comm, "commission_amount");
                        string levelInfo =
                            $"{comm["caption"]}: {comm["min_cases"]}";
                        string commRate = $"{comm["commission_rate"]}%";

                        SetLeft(ws, row, 1, levelInfo);
                        SetNumDecimal(ws, row, 2, Dec(comm, "total_cases")); // <-- decimal
                        SetRight(ws, row, 3, commRate);
                        SetCurr(ws, row, 4, bonus);
                        row++;
                    }
                    nIndex++;
                    totalBonus += bonus;
                }
            }

            // Sub-total row (cols A–E)
            StyleTopBorderBold(ws.Cell(row, 1));
            StyleTopBorderBold(ws.Cell(row, 2));
            var stCell = ws.Cell(row, 3);
            stCell.Value = "Sub Total";
            StyleTopBorderBold(stCell);
            SetTopBorderBoldCurr(ws, row, 4, totalBonus);

            // ── Summary section (cols F–L, starting at startRow) ──
            row = startRow;

            if (reportData.SummaryDetails.Rows.Count > 0)
            {
                var summary = reportData.SummaryDetails.Rows[0];
                decimal totalIntProfit =
                    Dec(summary, "total_international_profit");
                decimal totalIntCases =
                    Dec(summary, "total_international_cases");
                decimal realTotalIntCases =
                    reportData.SummaryRealCases.Rows.Count > 0
                        ? Dec(reportData.SummaryRealCases.Rows[0],
                              "total_international_real_cases")
                        : 0;
                decimal totalWH = Dec(summary, "total_sales");
                decimal totalRT = Dec(summary, "total_retail");
                decimal avgProfit = Dec(summary, "avg_profit_per_case");
                decimal totalCACases =
                    Dec(summary, "total_canadian_cases");
                decimal totalCAProfit =
                    Dec(summary, "total_canadian_profit");
                decimal rowWH = 0, rowRT = 0;

                if (commissionTypeID == 1 || commissionTypeID == 2
                    || commissionTypeID == 4)
                {
                    if (commissionTypeID != 1)
                    { rowWH = totalWH; rowRT = totalRT; }
                }
                else if (commissionTypeID == 3
                         && reportData.SummaryDetails.Rows.Count > 1)
                {
                    var s1 = reportData.SummaryDetails.Rows[1];
                    totalIntProfit +=
                        Dec(s1, "total_international_profit");
                    totalIntCases +=
                        Dec(s1, "total_international_cases");
                    avgProfit =
                        (avgProfit + Dec(s1, "avg_profit_per_case")) / 2;
                    totalWH += Dec(s1, "total_sales");
                    totalRT += Dec(s1, "total_retail");
                }

                // CND row
                if (commissionTypeID == 1 || commissionTypeID == 3)
                {
                    SetBoldLeft(ws, row, 6, "Total CND profit:");
                    SetCurr(ws, row, 7, totalCAProfit);
                    SetBoldLeft(ws, row, 8, "Total CND sold:");
                    SetNumDecimal(ws, row, 9, totalCACases); // <-- decimal
                    SetNumDecimal(ws, row, 10, totalCACases); // <-- decimal
                    SetCurr(ws, row, 11, totalWH);
                    SetCurr(ws, row, 12, totalRT);
                    row++;
                }

                decimal totalCases = totalCACases + totalIntCases;
                decimal totalRealCases = totalCACases + realTotalIntCases;
                decimal totalProfit = totalCAProfit + totalIntProfit;

                // International row
                SetBoldLeft(ws, row, 6, "Total Inter profit:");
                SetCurr(ws, row, 7, totalIntProfit);
                SetBoldLeft(ws, row, 8, "Total Inter sold:");
                SetNumDecimal(ws, row, 9, totalIntCases); // <-- decimal
                SetNumDecimal(ws, row, 10, realTotalIntCases); // <-- decimal
                SetCurr(ws, row, 11, rowWH);
                SetCurr(ws, row, 12, rowRT);
                row++;

                if (commissionTypeID == 2 || commissionTypeID == 4)
                {
                    row++;
                }
                else if (commissionTypeID == 3 || commissionTypeID == 1)
                {
                    // Total row with top border
                    SetTopBorderBoldLeft(ws, row, 6, "Total profit:");
                    SetTopBorderBoldCurr(ws, row, 7, totalProfit);
                    SetTopBorderBoldLeft(ws, row, 8, "Total cs sold:");
                    SetTopBorderBoldNumDecimal(ws, row, 9, totalCases); // <-- decimal
                    SetTopBorderBoldNumDecimal(ws, row, 10, totalRealCases); // <-- decimal
                    row++;
                    row++;
                }

                // Commission + Avg profit
                SetBoldLeft(ws, row, 6, "Commission:");
                SetCurr(ws, row, 7, totalBonus);
                SetBoldLeft(ws, row, 8, "Avg profit:");
                SetCurr(ws, row, 9, avgProfit);
                row++;

                // Net profit
                decimal netProfit = totalProfit - totalBonus;
                SetTopBorderBoldLeft(ws, row, 6, "Net profit:");
                SetTopBorderBoldCurr(ws, row, 7, netProfit);
            }

            // ── Target information ──
            if ((commissionTypeID == 1 || commissionTypeID == 3)
                && targetInfo.Rows.Count > 0)
            {
                row += 2;

                string minInTarget =
                    $"{targetInfo.Rows[0]["target_cases_intl"]} cases International wine";
                string minCaTarget =
                    $"{targetInfo.Rows[0]["target_cases_ca"]} cases Canadian wine";

                var tCell = ws.Cell(row, 1);
                tCell.Value = "Minimum Target";
                tCell.Style.Font.FontName = "Arial";
                tCell.Style.Font.FontSize = 10;
                tCell.Style.Font.Bold = true;
                tCell.Style.Alignment.Horizontal =
                    XLAlignmentHorizontalValues.Left;
                row++;

                if (commissionTypeID == 1)
                {
                    SetLeft(ws, row, 1, minInTarget);
                    row++;
                }
                SetLeft(ws, row, 1, minCaTarget);
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  Column Headers  (type 1 = customer, type 2 = wine)
        // ═══════════════════════════════════════════════════════════
        private static void WriteColumnHeaders(IXLWorksheet ws,
            ref int row, int headerType)
        {
            string[] headers;
            if (headerType == 1)
            {
                headers = new[]
                {
                    "Licensee#", "Customer", "Store type", "City",
                    "Address", "", "", "", "", "", "", ""
                };
            }
            else
            {
                headers = new[]
                {
                    "SKU#", "Product", "Liters", "Type", "Country",
                    "Bts sold", "Profit/btl", "Total profit",
                    "Case value", "Cases sold", "Whole sale",
                    "Retail sales"
                };
            }

            for (int c = 0; c < headers.Length; c++)
            {
                var cell = ws.Cell(row, c + 1);
                cell.Value = headers[c];
                cell.Style.Font.FontName = "Arial";
                cell.Style.Font.FontSize = 10;
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.Black;
                cell.Style.Fill.BackgroundColor = XLColor.Gainsboro;
                cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                cell.Style.Alignment.Horizontal =
                    XLAlignmentHorizontalValues.Left;
                cell.Style.Alignment.Vertical =
                    XLAlignmentVerticalValues.Bottom;

                if (c == 0)
                    cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                if (c == headers.Length - 1)
                    cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
            }
            row++;
        }

        // ═══════════════════════════════════════════════════════════
        //  Commission Column Headers  (green background)
        // ═══════════════════════════════════════════════════════════
        private static void WriteCommissionColumnHeaders(
            IXLWorksheet ws, ref int row, int commissionType)
        {
            string cellValue2 = commissionType switch
            {
                1 => "Total cases",
                4 => "Total cases",
                _ => "Total sales"
            };
            string cellValue3 = commissionType == 1 ? "Comm. rate" : "";

            string caseValueLabel = commissionType == 3
                ? "Case value - ALL"
                : "Case value sold";
            string caseValueLabel2 = commissionType == 3
                ? "Case value - Less BCLDB"
                : "Actual cases sold";

            string[] headers =
            {
                "Commission levels", cellValue2, cellValue3,
                "Comm. amount", "",
                "Total profit", "", "",
                caseValueLabel, caseValueLabel2,
                "Total WH sale", "Total RT sale"
            };

            for (int c = 0; c < headers.Length; c++)
            {
                var cell = ws.Cell(row, c + 1);
                cell.Value = headers[c];
                cell.Style.Font.FontName = "Arial";
                cell.Style.Font.FontSize = 10;
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.Green;
                cell.Style.Alignment.Horizontal =
                    XLAlignmentHorizontalValues.Left;
                cell.Style.Alignment.Vertical =
                    XLAlignmentVerticalValues.Bottom;
            }
            row++;
        }

        // ═══════════════════════════════════════════════════════════
        //  Cell-writing helpers
        // ═══════════════════════════════════════════════════════════

        private static void SetLeft(IXLWorksheet ws,
            int row, int col, string value)
        {
            var c = ws.Cell(row, col);
            c.Value = value;
            c.Style.Font.FontName = "Verdana";
            c.Style.Font.FontSize = 9;
            c.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Left;
        }

        private static void SetRight(IXLWorksheet ws,
            int row, int col, string value)
        {
            var c = ws.Cell(row, col);
            c.Value = value;
            c.Style.Font.FontName = "Verdana";
            c.Style.Font.FontSize = 9;
            c.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Right;
        }

        private static void SetCurr(IXLWorksheet ws,
            int row, int col, decimal value)
        {
            var c = ws.Cell(row, col);
            c.Value = (double)value;
            c.Style.Font.FontName = "Verdana";
            c.Style.Font.FontSize = 9;
            c.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Right;
            c.Style.NumberFormat.Format = CurrFmt;
        }

        private static void SetNum(IXLWorksheet ws,
            int row, int col, decimal value)
        {
            var c = ws.Cell(row, col);
            c.Value = (double)value;
            c.Style.Font.FontName = "Verdana";
            c.Style.Font.FontSize = 9;
            c.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Right;
            c.Style.NumberFormat.Format = "0";
        }

        // Helper for decimal numbers with 2 decimal places
        private static void SetNumDecimal(IXLWorksheet ws,
            int row, int col, decimal value)
        {
            var c = ws.Cell(row, col);
            c.Value = (double)value;
            c.Style.Font.FontName = "Verdana";
            c.Style.Font.FontSize = 9;
            c.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Right;
            c.Style.NumberFormat.Format = "0.00";
        }

        private static void SetBoldLeft(IXLWorksheet ws,
            int row, int col, string value)
        {
            var c = ws.Cell(row, col);
            c.Value = value;
            c.Style.Font.FontName = "Verdana";
            c.Style.Font.FontSize = 9;
            c.Style.Font.Bold = true;
            c.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Left;
        }

        private static void SetTopBorder(IXLWorksheet ws,
            int row, int col, string value)
        {
            var c = ws.Cell(row, col);
            c.Value = value;
            c.Style.Font.FontName = "Verdana";
            c.Style.Font.FontSize = 9;
            c.Style.Font.Bold = true;
            c.Style.Border.TopBorder = XLBorderStyleValues.Thin;
        }

        private static void SetTopBorderBoldNum(IXLWorksheet ws,
            int row, int col, object value)
        {
            var c = ws.Cell(row, col);
            if (value is decimal d) c.Value = (double)d;
            else c.Value = value?.ToString() ?? "";
            c.Style.Font.FontName = "Verdana";
            c.Style.Font.FontSize = 9;
            c.Style.Font.Bold = true;
            c.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Right;
            c.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            c.Style.NumberFormat.Format = "0";
        }

        private static void SetTopBorderBoldCurr(IXLWorksheet ws,
            int row, int col, decimal value)
        {
            var c = ws.Cell(row, col);
            c.Value = (double)value;
            c.Style.Font.FontName = "Verdana";
            c.Style.Font.FontSize = 9;
            c.Style.Font.Bold = true;
            c.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Right;
            c.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            c.Style.NumberFormat.Format = CurrFmt;
        }

        private static void SetTopBorderBoldLeft(IXLWorksheet ws,
            int row, int col, string value)
        {
            var c = ws.Cell(row, col);
            c.Value = value;
            c.Style.Font.FontName = "Verdana";
            c.Style.Font.FontSize = 9;
            c.Style.Font.Bold = true;
            c.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Left;
            c.Style.Border.TopBorder = XLBorderStyleValues.Thin;
        }

        private static void StyleTopBorderBold(IXLCell c)
        {
            c.Style.Font.FontName = "Verdana";
            c.Style.Font.FontSize = 9;
            c.Style.Font.Bold = true;
            c.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Right;
            c.Style.Border.TopBorder = XLBorderStyleValues.Thin;
        }

        // ═══════════════════════════════════════════════════════════
        //  Utility helpers
        // ═══════════════════════════════════════════════════════════

        private static void SetColumnWidths(IXLWorksheet ws)
        {
            for (int i = 0; i < ColWidths.Length; i++)
                ws.Column(i + 1).Width = ColWidths[i];
        }

        private static string SafeSheetName(string name,
            XLWorkbook workbook)
        {
            // Excel limits sheet names to 31 chars; strip invalid chars
            char[] invalid = { '\\', '/', '?', '*', '[', ']', ':' };
            string safe = name;
            foreach (var ch in invalid)
                safe = safe.Replace(ch, '_');
            if (safe.Length > 31) safe = safe[..31];

            // Ensure unique name
            string baseName = safe;
            int n = 1;
            while (workbook.Worksheets.Any(w => w.Name == safe))
            {
                string suffix = $"_{n++}";
                safe = baseName.Length + suffix.Length > 31
                    ? baseName[..(31 - suffix.Length)] + suffix
                    : baseName + suffix;
            }
            return safe;
        }

        private static decimal Dec(DataRow row, string column)
        {
            if (!row.Table.Columns.Contains(column)) return 0;
            var val = row[column];
            if (val == null || val == DBNull.Value) return 0;
            return Convert.ToDecimal(val);
        }

        private static string ToTitleCase(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(
                s.ToLower());
        }

        private static void SetTopBorderBoldNumDecimal(IXLWorksheet ws,
            int row, int col, decimal value)
        {
            var c = ws.Cell(row, col);
            c.Value = (double)value;
            c.Style.Font.FontName = "Verdana";
            c.Style.Font.FontSize = 9;
            c.Style.Font.Bold = true;
            c.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Right;
            c.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            c.Style.NumberFormat.Format = "0.00";
        }
    }
}
