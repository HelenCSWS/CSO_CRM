namespace CSO_MVC.Models
{
    public class CSWSProductOrderDetail
    {
        public DateTime DeliveryDate { get; set; }
        public int ProvinceId { get; set; }
        public string ProvinceName { get; set; } = string.Empty;
        public string ShortName { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string LicenseeNumber { get; set; } = string.Empty;
        public string CustomerAddress { get; set; } = string.Empty;
        public string InvoiceNumber { get; set; } = string.Empty;
        public decimal UnitsSold { get; set; }
        public decimal Price { get; set; }
        public decimal PromPrice { get; set; }
        public decimal Wholesale { get; set; }
        public string PayType { get; set; } = string.Empty;
        public int EstateId { get; set; }
        public string EstateName { get; set; } = string.Empty;
        public decimal Bonus { get; set; }                                                                                                                                                                                                                  
        public decimal Cost { get; set; }
        public decimal Profit { get; set; }
        public decimal PromProfit { get; set; }
    }
}
