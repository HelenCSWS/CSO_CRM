using ClosedXML.Excel;
using CSO_CRM.DAL;
using CSO_CRM.Models;

namespace CSO_CRM.BAL
{
    public class BAL_Reports
    {
        private readonly DAL_Reports _dalReports = new DAL_Reports();
        private List<CSWSProductOrderDetail> _lastOrders = new List<CSWSProductOrderDetail>();

        public IReadOnlyList<CSWSProductOrderDetail> LastOrders => _lastOrders.AsReadOnly();

        public List<CSWSEstate> GetCSWSProductBrand()
        {
            return _dalReports.GetCSWSProductBrand();
        }

        public List<int> GetMarketSalePeriod(int province, int? year = null)
        {
            return _dalReports.GetMarketSalePeriod(province, year);
        }

        public List<CSWSProductOrderDetail> GetCSWSProductsOrders(int estate_id, DateTime fromDate, DateTime toDate)
        {
            var rows = _dalReports.GetCSWSProductsOrders(estate_id, fromDate, toDate);
            _lastOrders = rows ?? new List<CSWSProductOrderDetail>();
            return _lastOrders;
        }

        // ── Converted from excelCSSalesSummary.class.php ──
        public byte[] GetCSWSProductsSalesReport(int estate_id, DateTime fromDate, DateTime toDate)
        {
            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Sales Summary");
            workbook.Properties.Title = "CSWS Products Sales Report";

            // Column widths A–Q (matching PHP columns array)
            double[] colWidths = { 10, 19, 11, 35, 10, 15, 9, 11, 13, 13, 10, 14, 13, 10, 15, 13, 13 };
            for (int c = 0; c < colWidths.Length; c++)
                ws.Column(c + 1).Width = colWidths[c];

            // ── Row 1: Title (PHP _writeTitle) ──
            string titleText = GetReportTitle(fromDate, toDate);
            var titleCell = ws.Cell(1, 1);
            titleCell.Value = titleText;
            ws.Range(1, 1, 1, 17).Merge();
            titleCell.Style.Font.FontName = "Arial";
            titleCell.Style.Font.FontSize = 10;
            titleCell.Style.Font.Bold = true;
            titleCell.Style.Font.FontColor = XLColor.Black;
            titleCell.Style.Fill.BackgroundColor = XLColor.White;
            titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            titleCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            ws.Row(1).Height = 35;

            // ── Row 2: Column headers (PHP _writeColumnHeaders) ──
            string[] headers =
            {
                "Province", "Consultant", "Invoice#", "Customer", "Store#",
                "Payment type", "Winelife", "B Stoppers", "Bermar units", "Bitters",
                "Sorbos", "Hot Sauce", "Cherries",
                "Total", "Commissions", "Cost", "Profit"
            };
            bool[] leftAligned = { true, true, true, true, false, true, false, false, false, false, false, false, false, false, false, false, false };

            for (int i = 0; i < headers.Length; i++)
            {
                var hCell = ws.Cell(2, i + 1);
                hCell.Value = headers[i];
                hCell.Style.Font.FontName = "Arial";
                hCell.Style.Font.FontSize = 10;
                hCell.Style.Font.Bold = true;
                hCell.Style.Font.FontColor = XLColor.Black;
                hCell.Style.Fill.BackgroundColor = XLColor.Gainsboro;
                hCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                hCell.Style.Alignment.Horizontal = leftAligned[i]
                    ? XLAlignmentHorizontalValues.Left
                    : XLAlignmentHorizontalValues.Right;
                hCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Bottom;
            }
            ws.Row(2).Height = 30;
            ws.SheetView.FreezeRows(2);

            // ── Fetch data (PHP: $rpData->getCSSalesTotal) ──
            var invoiceDatas = _dalReports.GetCSWSProductsOrders(estate_id, fromDate, toDate);

            // ── Tracking variables (matching PHP _writeData) ──
            int row = 3; // ClosedXML is 1-based; data starts at row 3
            int startUserRow = row;
            string lastPro = "";
            string lastUser = "";
            bool isFirst = true;

            // Province running totals
            decimal proTotalW = 0, proTotalBMStopper = 0, proTotalBM = 0;
            decimal proTotalBT = 0, proTotalSB = 0, proTotalHOT = 0, proTotalCherry = 0;
            decimal proTotal = 0, proTotalCM = 0, proCost = 0, proTotalPF = 0;

            // Grand running totals
            decimal gTotalW = 0, gTotalBMStopper = 0, gTotalBM = 0;
            decimal gTotalBT = 0, gTotalSB = 0, gTotalHOT = 0, gTotalCherry = 0;
            decimal gProTotal = 0, gProCM = 0, gProCost = 0, gProTotalPF = 0;

            foreach (var info in invoiceDatas)
            {
                string province = info.ShortName;
                string userName = info.UserName;
                string invoiceNo = info.InvoiceNumber;
                string store = info.CustomerName;
                string storeNo = info.LicenseeNumber;
                string payType = info.PayType;
                decimal qty = info.UnitsSold;
                decimal commission = info.Bonus;
                decimal cost = info.Cost;
                decimal profit = info.Profit;
                int estId = info.EstateId;
                decimal total = info.Price;
                string proId = info.ProvinceId.ToString();
                decimal qtyStopper = 0;

                // Winelife promotion: qty >= 24 uses promo pricing
                if (estId == 187 && qty >= 24)
                {
                    total = info.PromPrice;
                    profit = info.PromProfit;
                }

                // Bermar: separate stoppers from units
                if (estId == 188)
                {
                    qtyStopper = _dalReports.GetTotalStoppers(invoiceNo);
                    qty -= qtyStopper;
                }

                if (isFirst)
                {
                    lastPro = proId;
                    lastUser = userName;
                    startUserRow = row;
                    SetProductAccumulator(estId, qty, qtyStopper,
                        ref proTotalW, ref proTotalBMStopper, ref proTotalBM,
                        ref proTotalBT, ref proTotalSB, ref proTotalHOT, ref proTotalCherry);
                    proTotal = total;
                    proTotalCM = commission;
                    proTotalPF = profit;
                    proCost = cost;
                    isFirst = false;
                }
                else
                {
                    // ── Consultant change check ──
                    if (lastUser == userName)
                    {
                        userName = ""; // suppress repeated name
                    }
                    else
                    {
                        WriteConsultantTotalRow(ws, row, startUserRow, row);
                        lastUser = info.UserName;
                        row++;
                        startUserRow = row + 1;
                    }

                    // ── Province change check ──
                    if (lastPro == proId)
                    {
                        province = ""; // suppress repeated province
                        AddProductAccumulator(estId, qty, qtyStopper,
                            ref proTotalW, ref proTotalBMStopper, ref proTotalBM,
                            ref proTotalBT, ref proTotalSB, ref proTotalHOT, ref proTotalCherry);
                        proTotal += total;
                        proTotalCM += commission;
                        proTotalPF += profit;
                        proCost += cost;
                    }
                    else
                    {
                        WriteProvinceTotalRow(ws, row,
                            proTotalW, proTotalBMStopper, proTotalBM,
                            proTotalBT, proTotalSB, proTotalHOT, proTotalCherry,
                            proTotal, proTotalCM, proCost, proTotalPF);

                        // Accumulate to grand totals
                        gTotalW += proTotalW; gTotalBMStopper += proTotalBMStopper; gTotalBM += proTotalBM;
                        gTotalBT += proTotalBT; gTotalSB += proTotalSB;
                        gTotalHOT += proTotalHOT; gTotalCherry += proTotalCherry;
                        gProTotal += proTotal; gProCost += proCost;
                        gProCM += proTotalCM; gProTotalPF += proTotalPF;

                        // Reset province accumulators and init with current item
                        proTotalW = proTotalBMStopper = proTotalBM = 0;
                        proTotalBT = proTotalSB = proTotalHOT = proTotalCherry = 0;
                        SetProductAccumulator(estId, qty, qtyStopper,
                            ref proTotalW, ref proTotalBMStopper, ref proTotalBM,
                            ref proTotalBT, ref proTotalSB, ref proTotalHOT, ref proTotalCherry);
                        proTotal = total;
                        proTotalCM = commission;
                        proTotalPF = profit;
                        proCost = cost;

                        lastPro = proId;
                        row++;
                        startUserRow = row + 1;
                    }
                }

                // ── Write data row based on estate_id (PHP switch on $estate_id) ──
                WriteDataRow(ws, row, province, userName, invoiceNo, store, storeNo,
                    payType, qty, qtyStopper, total, commission, cost, profit, estId);
                row++;
            }

            // ── Final consultant total ──
            if (!isFirst)
            {
                WriteConsultantTotalRow(ws, row, startUserRow, row);
                row++;

                // ── Final province total ──
                WriteProvinceTotalRow(ws, row,
                    proTotalW, proTotalBMStopper, proTotalBM,
                    proTotalBT, proTotalSB, proTotalHOT, proTotalCherry,
                    proTotal, proTotalCM, proCost, proTotalPF);

                gTotalW += proTotalW; gTotalBMStopper += proTotalBMStopper; gTotalBM += proTotalBM;
                gTotalBT += proTotalBT; gTotalSB += proTotalSB;
                gTotalHOT += proTotalHOT; gTotalCherry += proTotalCherry;
                gProTotal += proTotal; gProCost += proCost;
                gProCM += proTotalCM; gProTotalPF += proTotalPF;

                // ── Grand total header row (repeats column labels) ──
                row++;
                WriteGrandTotalHeaderRow(ws, row);

                // ── Grand total row ──
                row++;
                WriteGrandTotalRow(ws, row,
                    gTotalW, gTotalBMStopper, gTotalBM,
                    gTotalBT, gTotalSB, gTotalHOT, gTotalCherry,
                    gProTotal, gProCM, gProCost, gProTotalPF);
            }

            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        // ── Title helper (PHP getReportTitle + ordinal) ──
        private static string GetReportTitle(DateTime from, DateTime to)
        {
            return $" Sales Summary report from {FormatOrdinalDate(from)} to {FormatOrdinalDate(to)}";
        }

        private static string FormatOrdinalDate(DateTime d)
        {
            string suffix = (d.Day / 10 % 10 != 1) ? (d.Day % 10) switch
            {
                1 => "st",
                2 => "nd",
                3 => "rd",
                _ => "th"
            } : "th";
            return $"{d:MMMM} {d.Day}{suffix} {d.Year}";
        }

        // ── Product accumulator helpers ──
        private static void SetProductAccumulator(int estId, decimal qty, decimal qtyStopper,
            ref decimal w, ref decimal bmStopper, ref decimal bm,
            ref decimal bt, ref decimal sb, ref decimal hot, ref decimal cherry)
        {
            switch (estId)
            {
                case 187: w = qty; break;
                case 188: bm = qty; bmStopper = qtyStopper; break;
                case 196: bt = qty; break;
                case 215: sb = qty; break;
                case 238: hot = qty; break;
                case 239: cherry = qty; break;
            }
        }

        private static void AddProductAccumulator(int estId, decimal qty, decimal qtyStopper,
            ref decimal w, ref decimal bmStopper, ref decimal bm,
            ref decimal bt, ref decimal sb, ref decimal hot, ref decimal cherry)
        {
            switch (estId)
            {
                case 187: w += qty; break;
                case 188: bm += qty; bmStopper += qtyStopper; break;
                case 196: bt += qty; break;
                case 215: sb += qty; break;
                case 238: hot += qty; break;
                case 239: cherry += qty; break;
            }
        }

        // ── Data row (PHP: switch on $estate_id for column placement) ──
        private static void WriteDataRow(IXLWorksheet ws, int row,
            string province, string userName, string invoiceNo, string store, string storeNo,
            string payType, decimal qty, decimal qtyStopper,
            decimal total, decimal commission, decimal cost, decimal profit, int estId)
        {
            const string currFmt = @"$#,##0.00;[Red]-$#,##0.00";

            // Cols A–F: common fields
            ws.Cell(row, 1).Value = province;
            ws.Cell(row, 2).Value = userName;
            ws.Cell(row, 3).Value = invoiceNo;
            ws.Cell(row, 4).Value = store;
            ws.Cell(row, 5).Value = storeNo;
            ws.Cell(row, 6).Value = payType;

            // Cols G–M: product-specific quantity (only the matching column gets the value)
            switch (estId)
            {
                case 187: // Winelife -> G
                    ws.Cell(row, 7).Value = qty;
                    break;
                case 188: // B Stoppers -> H, Bermar units -> I
                    if (qtyStopper != 0) ws.Cell(row, 8).Value = qtyStopper;
                    if (qty != 0) ws.Cell(row, 9).Value = qty;
                    break;
                case 196: // Bitters -> J
                    ws.Cell(row, 10).Value = qty;
                    break;
                case 215: // Sorbos -> K
                    ws.Cell(row, 11).Value = qty;
                    break;
                case 238: // Hot Sauce -> L
                    ws.Cell(row, 12).Value = qty;
                    break;
                case 239: // Cherries -> M
                    ws.Cell(row, 13).Value = qty;
                    break;
            }

            // Cols N–Q: currency columns
            ws.Cell(row, 14).Value = total;
            ws.Cell(row, 15).Value = commission;
            ws.Cell(row, 16).Value = cost;
            ws.Cell(row, 17).Value = profit;

            // Apply styles to entire row
            for (int c = 1; c <= 17; c++)
            {
                var cell = ws.Cell(row, c);
                cell.Style.Font.FontName = "Arial";
                cell.Style.Font.FontSize = 10;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }
            for (int c = 14; c <= 17; c++)
            {
                ws.Cell(row, c).Style.Font.FontSize = 9;
                ws.Cell(row, c).Style.NumberFormat.Format = currFmt;
                ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            }
        }

        // ── Consultant Total row (PHP: SUM formulas, red bold) ──
        private static void WriteConsultantTotalRow(IXLWorksheet ws, int row, int startRow, int endRow)
        {
            const string currFmt = @"$#,##0.00;[Red]-$#,##0.00";

            for (int c = 1; c <= 5; c++)
                ws.Cell(row, c).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

            var label = ws.Cell(row, 6);
            label.Value = "Consultant Total";
            ApplyRedBoldBorder(label);

            // G–M: SUM formulas (integer quantities)
            for (int c = 7; c <= 13; c++)
            {
                var cell = ws.Cell(row, c);
                cell.FormulaA1 = $"SUM({ColLetter(c)}{startRow}:{ColLetter(c)}{endRow})";
                ApplyRedBoldBorder(cell);
            }

            // N–Q: SUM formulas (currency)
            for (int c = 14; c <= 17; c++)
            {
                var cell = ws.Cell(row, c);
                cell.FormulaA1 = $"SUM({ColLetter(c)}{startRow}:{ColLetter(c)}{endRow})";
                ApplyRedBoldBorder(cell);
                cell.Style.Font.FontSize = 9;
                cell.Style.NumberFormat.Format = currFmt;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            }
        }

        // ── Province Total row (PHP: accumulated values, blue bold) ──
        private static void WriteProvinceTotalRow(IXLWorksheet ws, int row,
            decimal w, decimal bmStopper, decimal bm,
            decimal bt, decimal sb, decimal hot, decimal cherry,
            decimal total, decimal cm, decimal cost, decimal pf)
        {
            const string currFmt = @"$#,##0.00;[Red]-$#,##0.00";

            for (int c = 1; c <= 5; c++)
                ws.Cell(row, c).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

            var label = ws.Cell(row, 6);
            label.Value = "Province Total";
            ApplyBlueBoldBorder(label);

            // G–M: integer quantities
            decimal[] qtyValues = { w, bmStopper, bm, bt, sb, hot, cherry };
            for (int i = 0; i < qtyValues.Length; i++)
            {
                var cell = ws.Cell(row, 7 + i);
                cell.Value = qtyValues[i];
                ApplyBlueBoldBorder(cell);
            }

            // N–Q: currency
            decimal[] curValues = { total, cm, cost, pf };
            for (int i = 0; i < curValues.Length; i++)
            {
                var cell = ws.Cell(row, 14 + i);
                cell.Value = curValues[i];
                ApplyBlueBoldBorder(cell);
                cell.Style.Font.FontSize = 9;
                cell.Style.NumberFormat.Format = currFmt;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            }
        }

        // ── Grand Total header row (PHP: country total column headers) ──
        private static void WriteGrandTotalHeaderRow(IXLWorksheet ws, int row)
        {
            // A–E: empty, no border
            for (int c = 1; c <= 5; c++)
                ws.Cell(row, c).Style.Border.OutsideBorder = XLBorderStyleValues.None;

            // F: empty
            ws.Cell(row, 6).Value = "";

            string[] subHeaders = { "Winelife", "B Stoppers", "Bermar units", "Bitters",
                                    "Sorbos", "Hot Sauce", "Cherries",
                                    "Total", "Commissions", "Cost", "Profit" };
            for (int i = 0; i < subHeaders.Length; i++)
            {
                var cell = ws.Cell(row, 7 + i);
                cell.Value = subHeaders[i];
                cell.Style.Font.FontName = "Arial";
                cell.Style.Font.FontSize = 10;
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.Black;
                cell.Style.Fill.BackgroundColor = XLColor.Gainsboro;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Bottom;
            }
        }

        // ── Grand Total row (PHP: red bold, yellow background) ──
        private static void WriteGrandTotalRow(IXLWorksheet ws, int row,
            decimal w, decimal bmStopper, decimal bm,
            decimal bt, decimal sb, decimal hot, decimal cherry,
            decimal total, decimal cm, decimal cost, decimal pf)
        {
            const string currFmt = @"$#,##0.00;[Red]-$#,##0.00";

            // A–E: empty, no border
            for (int c = 1; c <= 5; c++)
                ws.Cell(row, c).Style.Border.OutsideBorder = XLBorderStyleValues.None;

            var label = ws.Cell(row, 6);
            label.Value = "Grand Total";
            ApplyGrandTotalStyle(label);

            // G–M: integer quantities
            decimal[] qtyValues = { w, bmStopper, bm, bt, sb, hot, cherry };
            for (int i = 0; i < qtyValues.Length; i++)
            {
                var cell = ws.Cell(row, 7 + i);
                cell.Value = qtyValues[i];
                ApplyGrandTotalStyle(cell);
            }

            // N–Q: currency
            decimal[] curValues = { total, cm, cost, pf };
            for (int i = 0; i < curValues.Length; i++)
            {
                var cell = ws.Cell(row, 14 + i);
                cell.Value = curValues[i];
                ApplyGrandTotalStyle(cell);
                cell.Style.Font.FontSize = 9;
                cell.Style.NumberFormat.Format = currFmt;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            }
        }

        // ── Style helpers ──
        private static void ApplyRedBoldBorder(IXLCell cell)
        {
            cell.Style.Font.FontName = "Arial";
            cell.Style.Font.FontSize = 10;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.Red;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        private static void ApplyBlueBoldBorder(IXLCell cell)
        {
            cell.Style.Font.FontName = "Arial";
            cell.Style.Font.FontSize = 10;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.Blue;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        private static void ApplyGrandTotalStyle(IXLCell cell)
        {
            cell.Style.Font.FontName = "Arial";
            cell.Style.Font.FontSize = 10;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.Red;
            cell.Style.Fill.BackgroundColor = XLColor.Yellow;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        private static string ColLetter(int col) => ((char)('A' + col - 1)).ToString();
    }
}
