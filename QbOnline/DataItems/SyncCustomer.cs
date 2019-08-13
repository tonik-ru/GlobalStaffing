using System;

namespace QbOnline.DataItems
{
    public class SyncCustomer
    {
        public int CustomerId { get; set; }
        public int Type { get; set; }
        public string Token { get; set; }
        public DateTime? TokenExpireDate { get; set; }
        public string CompanyId { get; set; }
        public string AccountingVendor { get; set; }
        public string AccountingCategory { get; set; }
        public string AccountingCustomer { get; set; }
        public string AccountingProxy { get; set; }
        public bool AccountingCustomerUpdated { get; set; }

        public string Name { get; set; }
        public string Email { get; set; }
        public string Company { get; set; }
        public string Address1 { get; set; }
        public string Address2 { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Zip { get; set; }
        public string Country { get; set; }
        public string Phone { get; set; }
    }
}
