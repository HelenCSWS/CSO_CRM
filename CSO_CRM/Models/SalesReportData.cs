using System.Data;

namespace CSO_CRM.Models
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

    public class ONLCBOData
    {
        public string licensee_number { get; set; }
        public string SKU { get; set; }
        public string product_name { get; set; }
        public string SetSubsetCode { get; set; }
        public string SetSubsetName { get; set; }
        public int AgentCode { get; set; }
        public string AgentName { get; set; }
        public int units_sold { get; set; }
        public string parent_licensee_number { get; set; }
        public string year_week { get; set; }
    }

    public class LCBOInventoryData
    {
        public string import_date { get; set; }
        public string sku { get; set; }
        public string product_name { get; set; }
        public string licensee_number { get; set; }
        public string listing_status { get; set; }
        public int qty_on_hand { get; set; }
    }
   
    public class NewCustomerProductResult
    {
        public List<string> NewCustomers { get; set; } = new List<string>();
        public List<string> NewProducts { get; set; } = new List<string>();
    }

    public class MBItems
    {
        public string sku { get; set; }
        public string status { get; set; }
        public int listing { get; set; }
        public string bottle_size { get; set; }
        public decimal retail_price { get; set; }
        public string product_name { get; set; }

        public int ava_cases { get; set; }
        public int ava_bottles { get; set; }
        public int cases_allocation { get; set; }
        public int units_allocation { get; set; }
        public string po_number { get; set; }
        public string po_due { get; set; }
        public int po_total { get; set; }
        public int total_on_order { get; set; }
    }


    public class MBInventoryData
    {
        public string sku { get; set; }
        public string product_name { get; set; }
        public string licensee_number { get; set; }
        public int onhand_cases { get; set; }
        public int onhand_bottles { get; set; }
        public string import_date { get; set; }

        public string year_week { get; set; }

    }

    public class MBLLSales
    {
        public string sku { get; set; }
        public string customer_no { get; set; }
        public string customer_name { get; set; }
        public string import_date { get; set; }

        public string year_week { get; set; }
        public int[] p { get; set; }
        
    }

    public class DistributionReportData {
        public string report_date { get; set; }

        public string report_week { get; set; }

        public int province_id { get; set; }

        public int report_type
        {
            get; set;
        }
    }
}
