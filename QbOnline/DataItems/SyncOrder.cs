#region using

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

#endregion

namespace QbOnline.DataItems
{
    public class SyncOrder
    {
        public int OrderId { get; set; }
        public List<OrderItem> OrderItems { get; set; }
        public Customer Customer { get; set; }
        public DateTime OrderDate { get; set; }

        public static List<SyncOrder> ConvertDtToSyncOrders(DataTable dt, string groupColumn)
        {
            List<SyncOrder> syncOrders = new List<SyncOrder>();
            var transactions = dt.AsEnumerable()
                .GroupBy(r => new { TransactionId = r.Field<int>(groupColumn) });

            foreach (var transactionInfo in transactions)
            {
                syncOrders.Add(new SyncOrder
                {
                    Customer = new Customer
                    {
                        CompanyId = transactionInfo.First().Field<string>("accountingCompany"),
                        Token = transactionInfo.First().Field<string>("accountingToken"),
                        TokenExpireDate = transactionInfo.First().Field<DateTime>("accountingTokenExpireDate"),
                        CustomerId = transactionInfo.First().Field<int>("customerID"),
                        AccountingVendor = transactionInfo.First().Field<string>("accountingVendor"),
                        AccountingCategory = transactionInfo.First().Field<string>("accountingCategory"),
                    },

                    OrderDate = transactionInfo.First().Field<DateTime>("invoiceDate"),
                    OrderId = transactionInfo.First().Field<int>("invoiceID"),

                    OrderItems = (transactionInfo.Select(i => new OrderItem()
                    {
                        AmountFlat = i.Field<decimal>("amountFiat"),
                        Description = i.Field<string>("description"),
                        Note = i.Field<string>("note"),
                        Qty = i.Field<int>("qty")
                    })).ToList()
                });
            }

            return syncOrders;
        }
    }
}
