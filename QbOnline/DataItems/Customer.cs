using System;

namespace QbOnline.DataItems
{
    public class Customer
    {
        public int CustomerId { get; set; }
        public string Type { get; set; }
        public string Token { get; set; }
        public DateTime TokenExpireDate { get; set; }
        public string CompanyId { get; set; }
        public string AccountingVendor { get; set; }
        public string AccountingCategory { get; set; }
    }
}
