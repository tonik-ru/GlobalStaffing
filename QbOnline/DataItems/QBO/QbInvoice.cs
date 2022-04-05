using System;

namespace QbOnline.DataItems.QBO
{
    public class QbInvoice
    {
        public string Id { get; set; }
        public string DocNumber { get; set; }
        public DateTime TxnDate { get; set; }
        public string PrivateNote { get; set; }
        public decimal Amount { get; set; }

        public override string ToString()
        {
            return DocNumber;
        }
    }
}