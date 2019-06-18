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
                string token;

                if (QbOnlineClient == null)
                {
                    token = qbToken; //get token from database

                    if (!string.IsNullOrEmpty(token))
                    {
                        QbOnlineClient = new QBOnlineClient(new RequestFactory(), сlientConfiguration);
                        QbOnlineClient.GetCurrentToken(token); //25/05/2018
                    }
                }

                QbOnlineClient.GetCurrentToken(QbOnlineClient.RefreshToken);

                //if (!string.IsNullOrEmpty(QbOnlineClient.RefreshToken)) // update token in database
                //    FileHelper.UpdateRefreshToken(QbOnlineClient.RefreshToken);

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


        #region old

        //        public static void InitializeQBOServiceContextUsingOAuth(string qbToken)
        //        {
        //            try
        //            {
        //                string token;

        //                if (settings.QbOnlineClient == null)
        //                {
        //                    token = FileHelper.ReadRefreshToken();

        //                    if (!string.IsNullOrEmpty(token))
        //                    {
        //                        settings.QbOnlineClient = new QBOnlineClient(settings.RequestFactory, settings.GetClientConfig());
        //                        settings.QbOnlineClient.GetCurrentToken(token); //25/05/2018
        //                    }
        //                }

        //                if (settings.QbOnlineClient.AccessToken == null)
        //                {
        //                    if (settings.BrowserBindings.Code == null)
        //                    {
        //                        token = FileHelper.ReadRefreshToken();
        //                        settings.QbOnlineClient.GetCurrentToken(token); //25/05/2018
        //                    }
        //                    else
        //                        settings.QbOnlineClient.GetToken(new NameValueCollection()
        //                        {
        //                            {"code", settings.BrowserBindings.Code},
        //                            {"grant_type", "authorization_code"}
        //                        });
        //                }
        //                else
        //                {
        //                    if (settings.QbOnlineClient.RefreshToken == null)
        //                        settings.QbOnlineClient.GetCurrentToken("Q011545321351qX5kO9Lv1QTrY1okVaIlQEvI8umhQMRC3ZlYp"); //25/05/2018
        //                    else
        //                        settings.QbOnlineClient.GetCurrentToken(settings.QbOnlineClient.RefreshToken);

        //                    if (!string.IsNullOrEmpty(settings.QbOnlineClient.RefreshToken))
        //                        FileHelper.UpdateRefreshToken(settings.QbOnlineClient.RefreshToken);
        //                }

        //                OAuth2RequestValidator reqValidator = new OAuth2RequestValidator(settings.QbOnlineClient.AccessToken);
        //                ServiceContext context = new ServiceContext(settings.QbOnlineClient.AccessToken,
        //                    settings.ClientConfiguration.RealmId, IntuitServicesType.QBO, reqValidator);
        //                //context.IppConfiguration.MinorVersion = new MinorVersion(){Qbo = "21"};
        //                context.IppConfiguration.MinorVersion.Qbo = "8";

        //#if TEST
        //                //sandbox
        //                context.IppConfiguration.BaseUrl.Qbo = "https://sandbox-quickbooks.api.intuit.com/";
        //#else
        //                //production
        //                //production
        //                context.IppConfiguration.BaseUrl.Qbo = "https://quickbooks.api.intuit.com/";
        //#endif

        //                context.IppConfiguration.Logger.RequestLog.EnableRequestResponseLogging = true;
        //                context.UseDataServices();
        //                Context = context;
        //                //MinorVersion represents the latest features/fields in the xsd supported by the QBO apis.
        //                //Read more details here- https://developer.intuit.com/docs/0100_quickbooks_online/0200_dev_guides/accounting/querying_data
        //                QbOnlineClient = settings.QbOnlineClient;
        //                //context.IppConfiguration.MinorVersion.Qbo = "8";
        //                //return context;
        //            }
        //            catch
        //            {
        //                throw new Exception("Refresh QuickBooks Authorization on Special Setting Tab");
        //            }
        //        }

        #endregion

        #endregion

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

        public List<QbCategory> GetCategoriesList(ServiceContext context)
        {
            var categories = new List<QbCategory>();

            var cmd = "SELECT * FROM Item WHERE Type = 'Category'";
            int countIteration = GetCountIteration<Item>(context, "Item");

            for (int i = 1; i <= countIteration + 1; i++)
            {
                var cmdBld = BuildCmd(cmd, i);

                QueryService<Item> entityQueryIntentory = new QueryService<Item>(context);
                List<Item> items = entityQueryIntentory.ExecuteIdsQuery(cmdBld).ToList<Item>();

                foreach (Item qbItem in items)
                {
                    var item = new QbCategory
                    {
                        Id = qbItem.Id,
                        Name = qbItem.Name,
                        FullyQualifiedName = qbItem.FullyQualifiedName
                    };
                    categories.Add(item);
                }
            }

            return categories;
        }

        #region Invoice

        //public void InsertNetOrdersToQB(ServiceContext context, List<SyncOrder> orders, List<QBCustomer> customers, out int errorCount, string discountAccId, string customItemAccId, string customItemCategoryId, string adjustmentItemId, ExtSettings extSettings)
        //{
        //    errorCount = 0;
        //    if (!customers.Any())
        //    {
        //        customers.AddRange(GetCustomersList());
        //    }

        //    //if (!qbCustomFields.Any())
        //    //{
        //    //    qbCustomFields.AddRange(GetCustomFields());
        //    //}

        //    //CheckCustomFields(qbCustomFields, extSettings);

        //    foreach (var order in orders)
        //    {
        //        order.ProcessMessage = null;
        //        //order.Color = ProcessColor.Empty;
        //        try
        //        {
        //            var shipAddr = order.SCEOrder.ShippingAddress;
        //            AccountAddress billAddr = null;
        //            var billCharge = order.SCEOrder.Charges.FirstOrDefault(c => c.CC != null);
        //            if (billCharge != null)
        //            {
        //                billAddr = billCharge.CC.Address;
        //            }

        //            if (order.QBCustomer?.Id == null)
        //            {
        //                var customer = FindCustomer(customers, order.SCEOrder.Account);
        //                if (customer == null)
        //                {
        //                    customer = InsertCustomer(order.SCEOrder.Account, shipAddr, billAddr, order);
        //                    customers.Add(customer);
        //                }
        //                order.QBCustomer = customer;
        //            }

        //            var shipName = order.QBCustomer.DisplayName;
        //            if (!string.IsNullOrEmpty(shipAddr?.CustomerName))
        //            {
        //                shipName = shipAddr.CustomerName;
        //            }

        //            var billName = order.QBCustomer.DisplayName;
        //            if (!string.IsNullOrEmpty(billAddr?.CustomerName))
        //            {
        //                billName = billAddr.CustomerName;
        //            }

        //            var lineAggregate = "";
        //            foreach (var item in order.OrderItems)
        //            {
        //                if (item.ProductID == -1)
        //                {
        //                    var qbItemId = FindItemBySku(item.PartNumber);
        //                    if (qbItemId != null)
        //                    {
        //                        item.QuickBooksId = qbItemId;
        //                    }
        //                    else
        //                    {
        //                        item.QuickBooksId = InsertCustomItemToQB(item, customItemAccId, customItemCategoryId);
        //                        scraper.MessagePrinter.PrintMessage(string.Format("Custom Item: {0} for SCE Order: {1} has added to Quick Books", item.PartNumber, order.OrderId));
        //                    }
        //                }
        //                lineAggregate += BuildLineAggregate(item, extSettings.UseBundlesSCEOnly, extSettings.AllowSendSimpleAsGroup);
        //            }
        //            if (order.TotalShipping > 0)
        //            {
        //                lineAggregate += ShippinLineAggregate(order.TotalShipping);
        //            }
        //            if (order.TotalDiscount < 0)
        //            {
        //                lineAggregate += DiscountLineAggregate(order.TotalDiscount, discountAccId);
        //            }
        //            if (order.TotalDiscount > 0)
        //            {
        //                lineAggregate += BuildAdjustmentLineAggregate(order, adjustmentItemId);
        //            }
        //            string shipVia = null;
        //            if (!string.IsNullOrEmpty(order.ShippingProvider))
        //            {
        //                shipVia = $"{order.ShippingProvider.PrepareForSql()} - {order.ShippingDescription.PrepareForSql()}".Truncate(ShipMethodLength);
        //            }

        //            lineAggregate = $"<LineAggregate>{lineAggregate}</LineAggregate>";

        //           System.Xml.Serialization.XmlSerializer serializer = new System.Xml.Serialization.XmlSerializer(typeof(LineAggregate));
        //            LineAggregate lineAggregatedes;
        //            using (TextReader reader = new StringReader(lineAggregate))
        //            {
        //                lineAggregatedes = (LineAggregate)serializer.Deserialize(reader);
        //            }

        //            List<Line> lines = new List<Line>();

        //            int counter = 1;
        //            foreach (var lineInfo in lineAggregatedes.Line)
        //            {
        //                Line line = new Line();

        //                if (lineInfo.DetailType == "SalesItemLineDetail")
        //                    line.DetailType = LineDetailTypeEnum.SalesItemLineDetail;
        //                else if (lineInfo.DetailType == "DiscountLineDetail")
        //                    line.DetailType = LineDetailTypeEnum.DiscountLineDetail;
        //                line.DetailTypeSpecified = true;

        //                line.LineNum = counter.ToString();
        //                line.Amount = lineInfo.Amount;
        //                line.AmountSpecified = true;
        //                line.Description = lineInfo.Description;

        //                if (line.DetailType == LineDetailTypeEnum.SalesItemLineDetail)
        //                    line.AnyIntuitObject = new SalesItemLineDetail
        //                    {
        //                        ItemRef = new ReferenceType { Value = lineInfo.SalesItemLineDetail?.ItemRef },
        //                        TaxCodeRef = new ReferenceType { Value = lineInfo.SalesItemLineDetail?.TaxCodeRef },
        //                        Qty = lineInfo.SalesItemLineDetail?.Qty ?? 0,
        //                        QtySpecified = true
        //                    };
        //                else if (line.DetailType == LineDetailTypeEnum.DiscountLineDetail)
        //                    line.AnyIntuitObject = new DiscountLineDetail
        //                    {
        //                        DiscountAccountRef = new ReferenceType { Value = lineInfo.DiscountLineDetail?.DiscountAccountRef },
        //                    };

        //                lines.Add(line);
        //                counter++;
        //            }

        //            DataService qbService = new DataService(context);

        //            Intuit.Ipp.Data.Invoice entity = new Intuit.Ipp.Data.Invoice
        //            {
        //                CustomerRef = new ReferenceType { Value = order.QBCustomer.Id },
        //                Line = lines.ToArray(),

        //                //CustomField = customfields.ToArray(),
        //                ShipAddr = new PhysicalAddress
        //                {
        //                    Country = shipAddr?.CountryCode.PrepareForSql(),
        //                    CountrySubDivisionCode = shipAddr?.StateAbbr.PrepareForSql(),
        //                    City = shipAddr?.City.PrepareForSql(),
        //                    Line1 = shipName.PrepareForSql(),
        //                    Line2 = shipAddr?.Address1.PrepareForSql(),
        //                    Line3 = shipAddr?.Address2.PrepareForSql(),
        //                    PostalCode = shipAddr?.Zip.PrepareForSql(),
        //                },
        //                TrackingNum = order.TrackingNumbers.PrepareForSql().Truncate(TrackNumLength),
        //                TxnDate = order.OrderDate,
        //                ShipDate = Convert.ToDateTime(order.ShipDate),
        //                ShipDateSpecified = true,
        //                TxnTaxDetail = new TxnTaxDetail
        //                {
        //                    TxnTaxCodeRef = new ReferenceType { Value = order.QBSalesTax?.Id },
        //                    TotalTax = Convert.ToDecimal(order.TotalTax),
        //                    TotalTaxSpecified = true,
        //                },
        //                TxnDateSpecified = true,
        //                ShipMethodRef = new ReferenceType { type = shipVia.PrepareForSql() },
        //                BillEmail = new EmailAddress { Address = order.QBCustomer.Email },
        //                BillAddr = new PhysicalAddress
        //                {
        //                    Country = billAddr?.CountryCode.PrepareForSql(),
        //                    CountrySubDivisionCode = billAddr?.StateAbbr.PrepareForSql(),
        //                    City = billAddr?.City.PrepareForSql(),
        //                    Line1 = billName.PrepareForSql(),
        //                    Line2 = billAddr?.Address1.PrepareForSql(),
        //                    Line3 = billAddr?.Address2.PrepareForSql(),
        //                    PostalCode = billAddr?.Zip.PrepareForSql(),
        //                },
        //                sparseSpecified = true,
        //            };

        //            var id = qbService.Add(entity);

        //            order.QBOrderId = id.Id;

        //            order.Import = false;
        //            order.Color = ProcessColor.AddedColor;
        //            order.Added = true;
        //            order.NotMarked = true;
        //            order.EditForbid = true;
        //        }
        //        catch (Exception e)
        //        {
        //            ++errorCount;
        //            string errorMsg = string.Empty;
        //            if (e.InnerException != null)
        //                errorMsg += $"{e.InnerException.Message} ";

        //            errorMsg += e.Message + e.StackTrace;
        //            order.ProcessMessage = errorMsg;
        //            order.Color = ProcessColor.ErrorColor;
        //        }
        //    }
        //}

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

        #endregion

    }
}
