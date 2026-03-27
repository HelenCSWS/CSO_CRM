using ClosedXML.Excel;
using CSO_MVC.DAL;
using CSO_MVC.Models;

namespace CSO_MVC.BAL
{
    public class BAL_Reports
    {
        private readonly DAL_Reports _dalReports = new DAL_Reports();

        public List<CSWSEstate> GetCSWSProductBrand()
        {
            return _dalReports.GetCSWSProductBrand();
        }

        public byte[] GetCSWSProductsSalesReport(int estate_id, DateTime fromDate, DateTime toDate)
        {
            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Sales Report");
            // Set workbook title (used as Excel file title/metadata)
            workbook.Properties.Title = "CSWS Products Sales Report";

            // Row 1: Title merged across all 15 columns
            var titleCell = ws.Cell(1, 1);
            titleCell.Value = $"Sales Summary report from {fromDate:MMMM d, yyyy} to {toDate:MMMM d, yyyy}";
            ws.Range(1, 1, 1, 15).Merge();
            titleCell.Style.Font.Bold = true;
            titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            // Set row heights
            ws.Row(1).Height = 35;

            // Row 2: Column headers A–O
            string[] headers =
            [
                "Province", "Consultant", "Invoice#", "Customer", "Store#",
                "Payment type", "Winelife", "B Stoppers", "Bitters",
                "Non-Alcoholic Beverages", "Cherries", "Total",
                "Commissions", "Cost", "Profit"
            ];

            for (int i = 0; i < headers.Length; i++)
            {
                var cell = ws.Cell(2, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            }

            // Set header row height
            ws.Row(2).Height = 30;

            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }
    }
}
