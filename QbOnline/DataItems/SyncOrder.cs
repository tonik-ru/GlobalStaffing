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

        #region Props

        public int OrderId { get; set; }
        public decimal Discount { get; set; }
        public decimal Shipping { get; set; }
        public decimal Tax { get; set; }
        public decimal ExchangeFee { get; set; }
        public decimal NetworkFee { get; set; }
        public string Coin { get; set; }
        public int TransactionType { get; set; }
        public string AccountingId { get; set; }
        public List<SyncOrderItem> OrderItems { get; set; }
        public SyncCustomer Customer { get; set; }
        public DateTime OrderDate { get; set; }
        public int coinId { get; set; }

        #endregion


        public static List<SyncOrder> ConvertDtToSyncOrders(DataSet ds)
        {
            List<SyncOrder> syncOrders = new List<SyncOrder>();

            foreach (DataRow dataRow in ds.Tables[0].Rows)
            {
                var syncOrder = new SyncOrder
                {
                    OrderId = dataRow.Field<int>("id"),
                    OrderDate = dataRow.Field<DateTime>("invoiceDate"),
                    Discount = dataRow.Field<decimal>("discount"),
                    Shipping = dataRow.Field<decimal>("shipping"),
                    Tax = dataRow.Field<decimal>("tax"),
                    ExchangeFee = dataRow.Field<decimal>("exchangeFee"),
                    NetworkFee = dataRow.Field<decimal>("networkFee"),
                    Coin = dataRow.Field<string>("toCoin"),
                    TransactionType = dataRow.Field<int>("transactionType"),
                    AccountingId =  dataRow.Field<string>("accountingID"),
                    coinId = dataRow.Field<int>("coinID"),

                    Customer = new SyncCustomer
                    {
                        CompanyId = dataRow.Field<string>("accountingCompany"),
                        Token = dataRow.Field<string>("accountingToken"),
                        TokenExpireDate = dataRow.Field<DateTime>("accountingTokenExpireDate"),
                        CustomerId = dataRow.Field<int>("customerID"),
                        AccountingVendor = dataRow.Field<string>("accountingVendor"),
                        AccountingCategory = dataRow.Field<string>("accountingCategory"),
                        Type = dataRow.Field<Byte>("type"),
                        AccountingCustomer = dataRow.Field<string>("accountingCustomer")
                    },

                    OrderItems = (dataRow.GetChildRows("Items").Select(i => new SyncOrderItem
                                                {
                                                    Amount = i.Field<decimal>("amount"),
                                                    Description = i.Field<string>("description")
                                                })).ToList()
                };

                syncOrders.Add(syncOrder);
            }

            return syncOrders;
        }
    }
}
