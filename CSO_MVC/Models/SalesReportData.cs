using System.Data;

namespace CSO_MVC.Models
{
    public class SalesReportData
    {
        public DataTable UserDetails { get; set; } = new DataTable();
        public DataTable StoreTypeDetails { get; set; } = new DataTable();
        public DataTable SalesDetails { get; set; } = new DataTable();
        public int TotalRecords { get; set; }
        public DataTable SummaryDetails { get; set; } = new DataTable();
        public DataTable SummaryRealCases { get; set; } = new DataTable();
        public DataTable CommissionDetails { get; set; } = new DataTable();
    }
}
