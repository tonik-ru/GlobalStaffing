using System;

namespace QbOnline.DataItems
{
    public class SyncCustomer
    {
        public int CustomerId { get; set; }
        public int Type { get; set; }
        public string Token { get; set; }
        public DateTime TokenExpireDate { get; set; }
        public string CompanyId { get; set; }
        public string AccountingVendor { get; set; }
        public string AccountingCategory { get; set; }
        public string AccountingCustomer { get; set; }
        public bool AccountingCustomerUpdated { get; set; }
    }
}
