#region using

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Intuit.Ipp.Core;
using Intuit.Ipp.Data;
using Intuit.Ipp.DataService;
using Intuit.Ipp.QueryFilter;
using Intuit.Ipp.Security;
using QbOnline.Client.Configuration;
using QbOnline.Client.Impl;
using QbOnline.Client.Infrastructure;
using QbOnline.DataItems.QBO;

#endregion

namespace QbOnline
{
    class QbHelper
    {
        #region const

        //quickbooks.api.intuit.com
        //api.intuit.com

#if TEST
        //sandbox Keys
        private const string ClientId = "Q0Qjc867cluzaxjSDVpvDEgecxBXXjSe2ksfTSjzLH1YSZtlrp";
        private const string ClientSecret = "FGcfeXc18SjQtPVE3I9dzHDkGhiBSH7NSoGlprHm";
        //private const string Scope = "com.intuit.quickbooks.accounting com.intuit.quickbooks.payment";
#else
        //Production
        //private const string ClientId = "qyprdWUdWkIgZbD9wDyJEqyPWOj2c0";
        //private const string ClientSecret = "lovqlScqU4HRN24vaEvQX102F02s7KGbXE20HRuc";

        //Production Igor
        //private const string ClientId = "Q0SGCeV2NQaGQUJlC5by9qprktMvW3wVjrUGsoDwqNcw6k8Mpl";
        //private const string ClientSecret = "bOYASN0VbKxQSDDb43ieS8rWJ5n6fcqXTYnar1Rh";

        //sandbox
        private const string ClientId = "Q0Qjc867cluzaxjSDVpvDEgecxBXXjSe2ksfTSjzLH1YSZtlrp";
        private const string ClientSecret = "FGcfeXc18SjQtPVE3I9dzHDkGhiBSH7NSoGlprHm";

#endif

        //private const string RedirectUrl = "https://developer.intuit.com/v2/OAuth2Playground/RedirectUrl";
        private const string RedirectUrl = "http://www.globalstaffing.io/qbToken.aspx";
        private const string Scope = "com.intuit.quickbooks.accounting";

        #endregion

        #region properties

        private QBOnlineClient QbOnlineClient { get; set; }

        #endregion

        #region Authorization

        public ServiceContext InitializeQBOServiceContextUsingOAuth(string qbToken, string companyId)
        {
            try
            {
                ClientConfiguration сlientConfiguration = GetClientConfig(companyId);

                if (QbOnlineClient == null)
                {
                    QbOnlineClient = new QBOnlineClient(new RequestFactory(), сlientConfiguration);
                    QbOnlineClient.GetCurrentToken(qbToken);
                }

                OAuth2RequestValidator reqValidator = new OAuth2RequestValidator(QbOnlineClient?.AccessToken);
                ServiceContext context = new ServiceContext(QbOnlineClient?.AccessToken,
                    сlientConfiguration.RealmId, IntuitServicesType.QBO, reqValidator);
                //context.IppConfiguration.MinorVersion = new MinorVersion(){Qbo = "21"};
                context.IppConfiguration.MinorVersion.Qbo = "8";

#if TEST
                //sandbox
                context.IppConfiguration.BaseUrl.Qbo = "https://sandbox-quickbooks.api.intuit.com/";
#else
                //production
                //context.IppConfiguration.BaseUrl.Qbo = "https://quickbooks.api.intuit.com/";
                context.IppConfiguration.BaseUrl.Qbo = "https://sandbox-quickbooks.api.intuit.com/";
#endif

                context.IppConfiguration.Logger.RequestLog.EnableRequestResponseLogging = true;
                context.UseDataServices();
                return context;
                //MinorVersion represents the latest features/fields in the xsd supported by the QBO apis.
                //Read more details here- https://developer.intuit.com/docs/0100_quickbooks_online/0200_dev_guides/accounting/querying_data
            }
            catch (Exception ex)
            {
                throw new Exception("Refresh QuickBooks Authorization", ex);
            }
        }

        public string UpdateToken(string qbToken, string companyId)
        {
            try
            {
                ClientConfiguration сlientConfiguration = GetClientConfig(companyId);

                if (QbOnlineClient == null)
                {
                    QbOnlineClient = new QBOnlineClient(new RequestFactory(), сlientConfiguration);
                    QbOnlineClient.GetCurrentToken(qbToken);
                }

                return QbOnlineClient.RefreshToken;
            }
            catch (Exception ex)
            {
                throw new Exception("Refresh QuickBooks Authorization", ex);
            }
        }

        public string GetTokenWithCode(string companyId, string code)
        {
            try
            {
                ClientConfiguration сlientConfiguration = GetClientConfig(companyId);
                QbOnlineClient = new QBOnlineClient(new RequestFactory(), сlientConfiguration);

                QbOnlineClient?.GetToken(new NameValueCollection
                    {
                        {"code", code},
                        {"grant_type", "authorization_code"}
                    });

                QbOnlineClient.GetCurrentToken(QbOnlineClient.RefreshToken);

                return QbOnlineClient.RefreshToken;
            }
            catch (Exception ex)
            {
                throw new Exception("Refresh QuickBooks Authorization on Special Setting Tab", ex);
            }
        }

        public static ClientConfiguration GetClientConfig(string companyId)
        {
            return new ClientConfiguration
            {
                ClientId = ClientId,
                ClientSecret = ClientSecret,
                RedirectUri = RedirectUrl,
                Scope = Scope,
                RealmId = companyId
            }; ;
        }

        #endregion

        #region Vendors

        public List<QbVendor> GetVendors(ServiceContext context)
        {
            var itemsList = new List<QbVendor>();
            var cmd = "SELECT * FROM Vendor";

            int countIteration = GetCountIteration<Vendor>(context, "Vendor");

            for (int i = 1; i <= countIteration + 1; i++)
            {
                var cmdBld = BuildCmd(cmd, i);

                QueryService<Vendor> entityQueryIntentory = new QueryService<Vendor>(context);
                List<Vendor> vendors = entityQueryIntentory.ExecuteIdsQuery(cmdBld).ToList<Vendor>();
                //WriteToXmlFile("vendors.xml", vendors);
                foreach (Vendor qbItem in vendors)
                {
                    var item = new QbVendor
                    {
                        Id = qbItem.Id,
                        Name = qbItem.DisplayName
                    };
                    itemsList.Add(item);
                }
            }

            return itemsList;
        }

        #endregion

        #region Categories Account

        public List<QbAccount> GetCategoriesList(ServiceContext context)
        {
            var accounts = new List<QbAccount>();

            var cmd = "SELECT * FROM Account WHERE Active = True";

            int countIteration = GetCountIteration<Account>(context, "Account");

            for (int i = 1; i <= countIteration + 1; i++)
            {
                var cmdBld = BuildCmd(cmd, i);

                QueryService<Account> entityQueryIntentory = new QueryService<Account>(context);
                List<Account> qbAccounts = entityQueryIntentory.ExecuteIdsQuery(cmdBld).ToList<Account>();

                foreach (Account qbItem in qbAccounts)
                {
                    var item = new QbAccount
                    {
                        Id = qbItem.Id,
                        Name = qbItem.Name,
                        //FullyQualifiedName = qbItem.FullyQualifiedName,
                        //AccountType = qbItem.AccountType.ToString(),
                        //Classification = qbItem.Classification.ToString()
                    };
                    accounts.Add(item);
                }
            }

            return accounts;
        }

        #endregion

        #region Purchase

        public void InsertPurchaseOrdersToQB(ServiceContext context, DataItems.SyncOrder syncOrder)
        {
            try
            {
                foreach (var item in syncOrder.OrderItems)
                {
                    //if (item.ProductID == -1)
                    //{
                    //    var qbItemId = FindItemBySku(item.PartNumber);
                    //    if (qbItemId != null)
                    //    {
                    //        item.QuickBooksId = qbItemId;
                    //    }
                    //    else
                    //    {
                    //        item.QuickBooksId = InsertCustomItemToQB(item, customItemAccId, customItemCategoryId);
                    //    }
                    //}
                }

                List<Line> lines = new List<Line>();

                int counter = 1;
                foreach (var lineInfo in syncOrder.OrderItems)
                {
                    Line line = new Line();

                    //if (lineInfo.DetailType == "SalesItemLineDetail")
                    line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
                    //else if (lineInfo.DetailType == "DiscountLineDetail")
                    //    line.DetailType = LineDetailTypeEnum.DiscountLineDetail;
                    line.DetailTypeSpecified = true;
                    line.LineNum = counter.ToString();
                    line.Amount = lineInfo.AmountFlat;
                    line.AmountSpecified = true;
                    line.Description = lineInfo.Description;

                    //if (line.DetailType == LineDetailTypeEnum.AccountBasedExpenseLineDetail)
                    //    line.AnyIntuitObject = new SalesItemLineDetail
                    //    {
                    //        //ItemRef = new ReferenceType { Value = lineInfo.SalesItemLineDetail?.ItemRef },
                    //        //TaxCodeRef = new ReferenceType { Value = lineInfo.SalesItemLineDetail?.TaxCodeRef },
                    //        Qty = lineInfo.Qty,
                    //        QtySpecified = true
                    //    };

                    AccountBasedExpenseLineDetail lineDetail = new AccountBasedExpenseLineDetail();
                    //Account lineAccount = Helper.FindOrAddAccount(context, AccountTypeEnum.Expense, AccountClassificationEnum.Expense);
                    lineDetail.AccountRef = new ReferenceType { Value = "55" };
                    lineDetail.BillableStatus = BillableStatusEnum.NotBillable;
                    //lineDetail.TaxAmount = new Decimal(10.00);
                    //lineDetail.TaxAmountSpecified = true;
                    line.AnyIntuitObject = lineDetail;
                    //else if (line.DetailType == LineDetailTypeEnum.DiscountLineDetail)
                    //    line.AnyIntuitObject = new DiscountLineDetail
                    //    {
                    //        DiscountAccountRef = new ReferenceType { Value = lineInfo.DiscountLineDetail?.DiscountAccountRef },
                    //    };

                    lines.Add(line);
                    counter++;
                }

                DataService qbService = new DataService(context);

                Intuit.Ipp.Data.Purchase entity = new Intuit.Ipp.Data.Purchase()
                {
                    //CustomerRef = new ReferenceType { Value = syncOrder.Customer.AccountingVendor },
                    AccountRef = new ReferenceType { Value = "45" },
                    Line = lines.ToArray(),

                    PaymentType = PaymentTypeEnum.Cash,
                    PaymentTypeSpecified = true,

                    TxnDate = syncOrder.OrderDate,
                    sparseSpecified = true,
                };

                var id = qbService.Add(entity);

                //order.QBOrderId = id.Id;
            }
            catch (Exception ex)
            {
                string errorMsg = string.Empty;
                if (ex.InnerException != null)
                    errorMsg += $"{ex.InnerException.Message} ";

                throw new Exception(errorMsg, ex);
            }
        }

        #endregion

        #region Help Methods

        private static int GetCountIteration<T>(ServiceContext context, string table)
        {
            QueryService<T> inService = new QueryService<T>(context);

            int count = inService.ExecuteIdsQuery($"select Count(*) from {table}").Count();

            return count / 1000;
        }

        private static string BuildCmd(string cmd, int i)
        {
            return i == 1 ? $"{cmd} STARTPOSITION {i} MAXRESULTS 1000" : $"{cmd} STARTPOSITION {(i - 1) * 1000} MAXRESULTS 1000";
        }

        public static void WriteToXmlFile<T>(string filePath, T objectToWrite, bool append = false) where T : new()
        {
            System.IO.TextWriter writer = null;
            try
            {
                var serializer = new System.Xml.Serialization.XmlSerializer(typeof(T));
                writer = new System.IO.StreamWriter(filePath, append);
                serializer.Serialize(writer, objectToWrite);
                writer.Flush();
            }
            finally
            {
                writer?.Close();
            }
        }

        public static T ReadFromXmlFile<T>(string filePath) where T : new()
        {
            System.IO.TextReader reader = null;
            try
            {
                var serializer = new System.Xml.Serialization.XmlSerializer(typeof(T));
                reader = new System.IO.StreamReader(filePath);
                return (T)serializer.Deserialize(reader);
            }
            finally
            {
                reader?.Close();
            }
        }

        #endregion

    }
}
