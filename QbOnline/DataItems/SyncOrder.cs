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
        public int? AccountingId { get; set; }
        public string AttachmentId { get; set; }
        public List<SyncOrderItem> OrderItems { get; set; }
        public SyncCustomer Customer { get; set; }
        public DateTime? OrderDate { get; set; }
        public int coinId { get; set; }
        public DataRow SourceRow { get; set; }

        #endregion


        public static List<SyncOrder> ConvertDtToSyncOrders(DataSet ds, int CustomerID)
        {
            List<SyncOrder> syncOrders = new List<SyncOrder>();

            foreach (DataRow dataRow in ds.Tables[0].Select("customerID=" + CustomerID.ToString()))
            {
                var syncOrder = new SyncOrder
                {
                    SourceRow = dataRow,
                    OrderId = dataRow.Field<int>("id"),
                    AttachmentId = dataRow.Field<string>("attachmentID"),
                    OrderDate = dataRow.Field<DateTime?>("invoiceDate"),
                    Discount = dataRow.Field<decimal>("discount"),
                    Shipping = dataRow.Field<decimal>("shipping"),
                    Tax = dataRow.Field<decimal>("tax"),
                    ExchangeFee = dataRow.Field<decimal>("exchangeFee"),
                    NetworkFee = dataRow.Field<decimal>("networkFee"),
                    Coin = dataRow.Field<string>("toCoin"),
                    TransactionType = dataRow.Field<int>("transactionType"),
                    AccountingId =  dataRow.Field<int?>("accountingID"),
                    coinId = dataRow.Field<int>("coinID"),

                    Customer = new SyncCustomer
                    {
                        CompanyId = dataRow.Field<string>("accountingCompany"),
                        Token = dataRow.Field<string>("accountingToken"),
                        TokenExpireDate = dataRow.Field<DateTime?>("accountingTokenExpireDate"),
                        CustomerId = dataRow.Field<int>("customerID"),
                        AccountingVendor = dataRow.Field<string>("accountingVendor"),
                        AccountingCategory = dataRow.Field<string>("accountingCategory"),
                        Type = dataRow.Field<int>("type"),
                        AccountingCustomer = dataRow.Field<string>("accountingCustomer"),
                        AccountingProxy = dataRow.Field<string>("accountingProxy")
                    },

                    OrderItems = (dataRow.GetChildRows("Items").Select(i => new SyncOrderItem
                                                {
                                                    Amount = i.Field<decimal>("amount"),
                                                    Description = i.Field<string>("description")
                                                })).ToList()
                };

                if (syncOrder.TransactionType == 100 && !string.IsNullOrEmpty(syncOrder.Customer.AccountingCustomer))
                {
                    string[] customerInfo = syncOrder.Customer.AccountingCustomer.Split('|');

                    syncOrder.Customer.Name =  customerInfo[0];
                    syncOrder.Customer.Company = customerInfo[1];
                    syncOrder.Customer.Address1 = customerInfo[2];
                    syncOrder.Customer.Address2 = customerInfo[3];
                    syncOrder.Customer.City = customerInfo[4];
                    syncOrder.Customer.State = customerInfo[5];
                    syncOrder.Customer.Zip = customerInfo[6];
                    syncOrder.Customer.Country = customerInfo[7];
                    syncOrder.Customer.Phone = customerInfo[8];
                    syncOrder.Customer.Email = customerInfo[9];
                }

                syncOrders.Add(syncOrder);
            }

            return syncOrders;
        }
    }
}
