#region using

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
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
using QbOnline.DataItems;
using QbOnline.DataItems.QBO;
using QbOnline.Extensions;

#endregion

namespace QbOnline
{
    class QbHelper
    {

        #region const

        #region Old

        //private const string Discount = "Discount";
        //private const string TransferFee = "TransferFee";
        //private const string UndepositedFunds = "UndepositedFunds";
        //private const string Shipping = "Shipping";
        //private const string NetworkFee = "NetworkFee";
        //private const string Tax = "Tax";

        #endregion

        private const string Discount = "Discount";
        private const string TransferFee = "Transfer Fee";
        private const string Shipping = "Shipping Fee";
        private const string ExchangeFee = "Exchange Fee";
        private const string Tax = "Tax";
        private const string IncomeItem = "Incoming";
        private const string SaleAccount = "Sales";
        private const string SalesOfProductIncomeSubType = "SalesOfProductIncome";
        private const string CashOnHandSubType = "CashOnHand";
        private const string BankChargesSubType = "BankCharges";

        private const string CashOnHand = "Cash on hand";
        private const string DefaultEmail = "alex@globalstaffing.io";

        //Production Igor
        private const string ClientIdProduction = "Q0GbHkeSL53bz3Ow98nsT09yG1ZpVTZs7P9A9RnIJQdU3t22YK";
        private const string ClientSecretProduction = "7UQ8sSO5t9QoVuyvgKpepPeDRnuWuEs6Ocp0nIaQ";

        //sandbox
        private const string ClientIdSandBox = "Q0Qjc867cluzaxjSDVpvDEgecxBXXjSe2ksfTSjzLH1YSZtlrp";
        private const string ClientSecretSandBox = "FGcfeXc18SjQtPVE3I9dzHDkGhiBSH7NSoGlprHm";

        //private const string RedirectUrl = "https://developer.intuit.com/v2/OAuth2Playground/RedirectUrl";
        private const string RedirectUrl = "https://www.globalstaffing.io/qbToken.aspx";
        private const string Scope = "com.intuit.quickbooks.accounting";
        private const string SandboxUrl = "https://sandbox-quickbooks.api.intuit.com/";
        private const string ProductionUrl = "https://quickbooks.api.intuit.com/";

        #endregion

        #region properties

        private QBOnlineClient QbOnlineClient { get; set; }

        #endregion

        #region Authorization

        public ServiceContext InitializeQBOServiceContextUsingOAuth(string qbToken, string companyId, out string currentToken)
        {
            currentToken = "";
            try
            {
                ClientConfiguration сlientConfiguration = GetClientConfig(companyId);

                if (QbOnlineClient == null)
                {
                    QbOnlineClient = new QBOnlineClient(new RequestFactory(), сlientConfiguration);
                    QbOnlineClient.GetCurrentToken(qbToken);
                    currentToken = QbOnlineClient.RefreshToken;
                }

                OAuth2RequestValidator reqValidator = new OAuth2RequestValidator(QbOnlineClient?.AccessToken);
                ServiceContext context = new ServiceContext(QbOnlineClient?.AccessToken,
                    сlientConfiguration.RealmId, IntuitServicesType.QBO, reqValidator);
                //context.IppConfiguration.MinorVersion = new MinorVersion(){Qbo = "21"};
                context.IppConfiguration.MinorVersion.Qbo = "8";

                var isSandbox = ConfigurationManager.AppSettings["QbSandbox"];
                context.IppConfiguration.BaseUrl.Qbo = isSandbox != null && isSandbox == "1" ? SandboxUrl : ProductionUrl;

                context.IppConfiguration.Logger.RequestLog.EnableRequestResponseLogging = true;
                context.UseDataServices();
                return context;
                //MinorVersion represents the latest features/fields in the xsd supported by the QBO apis.
                //Read more details here- https://developer.intuit.com/docs/0100_quickbooks_online/0200_dev_guides/accounting/querying_data
            }
            catch (UnexpectedResponseException ex)
            {
                throw new Exception(ex.FieldName, ex);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message, ex);
            }
        }

        public string GetCurrentToken(string qbToken, string companyId)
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
            catch (UnexpectedResponseException ex)
            {
                throw new Exception(ex.FieldName, ex);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message, ex);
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
            catch (UnexpectedResponseException ex)
            {
                throw new Exception(ex.FieldName, ex);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message, ex);
            }
        }

        public static ClientConfiguration GetClientConfig(string companyId)
        {
            var isSandbox = ConfigurationManager.AppSettings["QbSandbox"];

            return new ClientConfiguration
            {
                ClientId = isSandbox != null && isSandbox == "1" ? ClientIdSandBox : ClientIdProduction,
                ClientSecret = isSandbox != null && isSandbox == "1" ? ClientSecretSandBox : ClientSecretProduction,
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

                QueryService<Vendor> entityQuery = new QueryService<Vendor>(context);
                List<Vendor> vendors = entityQuery.ExecuteIdsQuery(cmdBld).ToList<Vendor>();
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

        #region Categories Account Customers


        #region Get

        public List<QbCustomer> GetCustomersList(ServiceContext context, string name = "")
        {
            var customers = new List<QbCustomer>();

            var cmd = "SELECT * FROM Customer";

            if (!string.IsNullOrEmpty(name))
                cmd += $" WHERE DisplayName = '{name}'";

            int countIteration = GetCountIteration<Customer>(context, "Customer");

            for (int i = 1; i <= countIteration + 1; i++)
            {
                var cmdBld = BuildCmd(cmd, i);

                QueryService<Customer> entityQuery = new QueryService<Customer>(context);
                List<Customer> qbCustomers = entityQuery.ExecuteIdsQuery(cmdBld).ToList<Customer>();

                foreach (Customer qbItem in qbCustomers)
                {
                    var item = new QbCustomer
                    {
                        Id = qbItem.Id,
                        DisplayName = qbItem.DisplayName
                    };
                    customers.Add(item);
                }
            }

            return customers;
        }

        public List<QbAccount> GetCategoriesList(ServiceContext context, string name = "", string accountSubType = "", IEnumerable<string> names = null)
        {
            var accounts = new List<QbAccount>();

            var cmd = "SELECT * FROM Account WHERE Active = True";

            if (!string.IsNullOrEmpty(name))
                cmd += $" AND Name = '{name}'";

            if (!string.IsNullOrEmpty(accountSubType))
                cmd += $" AND AccountSubType = '{accountSubType}'";

            if (names != null)
            {
                var namesForIn = string.Join(",", names.Select(i=>$"'{i}'"));
                cmd += $" AND name IN ({namesForIn})";
            }

            int countIteration = GetCountIteration<Account>(context, "Account");

            for (int i = 1; i <= countIteration + 1; i++)
            {
                var cmdBld = BuildCmd(cmd, i);

                QueryService<Account> entityQuery = new QueryService<Account>(context);
                List<Account> qbAccounts = entityQuery.ExecuteIdsQuery(cmdBld).ToList<Account>();

                foreach (Account qbItem in qbAccounts)
                {
                    var item = new QbAccount
                    {
                        Id = qbItem.Id,
                        Name = qbItem.Name,
                        //FullyQualifiedName = qbItem.FullyQualifiedName,
                        AccountType = qbItem.AccountType.ToString(),
                        AccountSubType = qbItem.AccountSubType
                        //Classification = qbItem.Classification.ToString()
                    };
                    accounts.Add(item);
                }
            }

            return accounts;
        }

        #endregion

        #region Insert

        private string InsertCustomer(ServiceContext context, string name)
        {
            DataService qbService = new DataService(context);

            Intuit.Ipp.Data.Customer entity = new Intuit.Ipp.Data.Customer()
            {
                DisplayName = name
            };

            var id = qbService.Add(entity);
            return id.Id;
        }

        private string InsertAccount(ServiceContext context, AccountTypeEnum accountType, AccountClassificationEnum classification, string name, string accountSubType = "")
        {
            DataService qbService = new DataService(context);

            Intuit.Ipp.Data.Account entity = new Intuit.Ipp.Data.Account()
            {
                Name = name,
                AccountType = accountType,
                AccountTypeSpecified = true,
                AccountSubType = !string.IsNullOrEmpty(accountSubType) ? accountSubType : null,                
                Classification = classification,
                ClassificationSpecified = true
            };

            var id = qbService.Add(entity);
            return id.Id;
        }

        #endregion


        #endregion

        #region Products


        #region Get

        private string FindItemBySku(ServiceContext context, string productSku)
        {
            var cmd = $"SELECT Id FROM Item WHERE Name = '{productSku}'";

            QueryService<Item> entityQueryIntentory = new QueryService<Item>(context);
            List<Item> items = entityQueryIntentory.ExecuteIdsQuery(cmd).ToList<Item>();

            if (items.Any())
                return items[0].Id;

            return null;
        }

        #endregion

        #region Insert

        private string InsertCustomItem(ServiceContext context, string name, string description, string accountId)
        {
            DataService qbService = new DataService(context);

            Intuit.Ipp.Data.Item entity = new Intuit.Ipp.Data.Item()
            {
                Name = name,
                Type = ItemTypeEnum.NonInventory,
                TypeSpecified = true,
                IncomeAccountRef = new ReferenceType() { Value = accountId },
                Description = description,
                sparseSpecified = true,
            };

            var id = qbService.Add(entity);

            return id.Id;
        }

        #endregion


        #endregion

        #region Sales Receipt

        public string InsertSalesReceipt(ServiceContext context, SyncOrder syncOrder)
        {
            try
            {
                var payments = GetPaymentMethodsList(context, syncOrder.Coin);
                string paymentMethodId = payments.Find(i => string.Equals(i.Name, syncOrder.Coin, StringComparison.OrdinalIgnoreCase))?.Id;
                if (string.IsNullOrEmpty(paymentMethodId))
                    paymentMethodId = CreatePaymentMethod(context, syncOrder.Coin);

                var accounts = GetCategoriesList(context,
                    names: new List<string> { CashOnHand, SaleAccount });

                string accountId = accounts.Find(i => string.Equals(i.Name, CashOnHand))?.Id;
                if (string.IsNullOrEmpty(accountId))
                {
                    accountId = InsertAccount(context, AccountTypeEnum.Bank, AccountClassificationEnum.Asset, CashOnHand, CashOnHandSubType);
                }

                string salesAccountId = accounts.Find(i => string.Equals(i.Name, SaleAccount))?.Id;
                if (string.IsNullOrEmpty(salesAccountId))
                {
                    salesAccountId = InsertAccount(context,AccountTypeEnum.Income, AccountClassificationEnum.Asset, SaleAccount, SalesOfProductIncomeSubType);
                }

                string customerId = string.Empty;
                if (string.IsNullOrEmpty(syncOrder.Customer.AccountingCustomer))
                {
                    var customers = GetCustomersList(context, syncOrder.Coin);
                    customerId = customers.Find(i => string.Equals(i.DisplayName, syncOrder.Coin))?.Id;
                    if (string.IsNullOrEmpty(customerId))
                    {
                        customerId = InsertCustomer(context, syncOrder.Coin);
                        syncOrder.Customer.AccountingCustomer = customerId;
                        syncOrder.Customer.AccountingCustomerUpdated = true;
                    }
                }

                List<Line> lines = new List<Line>();
                int counter = 1;

                #region Items

                string lineItemId = FindItemBySku(context, IncomeItem);
                if (string.IsNullOrEmpty(lineItemId))
                    lineItemId = InsertCustomItem(context, IncomeItem, IncomeItem, salesAccountId);

                Line line = new Line();
                line.LineNum = counter.ToString();
                line.DetailType = LineDetailTypeEnum.SalesItemLineDetail;
                line.DetailTypeSpecified = true;
                line.Amount = syncOrder.OrderItems.Sum(i => i.Amount);
                line.AmountSpecified = true;
                line.Description = IncomeItem;

                SalesItemLineDetail lineDetail = new SalesItemLineDetail();
                lineDetail.ItemRef = new ReferenceType { name =  IncomeItem ,Value = lineItemId };
                lineDetail.Qty = 1;
                lineDetail.QtySpecified = true;
                line.AnyIntuitObject = lineDetail;
                lines.Add(line);

                #endregion

                DataService qbService = new DataService(context);
                Intuit.Ipp.Data.SalesReceipt entity = new Intuit.Ipp.Data.SalesReceipt()
                {
                    Line = lines.ToArray(),
                    BillEmail = new EmailAddress { Address = DefaultEmail },
                    TotalAmt = syncOrder.OrderItems.Sum(i => i.Amount),
                    TotalAmtSpecified = true,
                    TxnDate = DateTime.Now,
                    TxnDateSpecified = true,
                    CustomerRef = new ReferenceType { Value = customerId },
                    PaymentMethodRef = new ReferenceType { Value = paymentMethodId },
                    DepositToAccountRef = new ReferenceType { Value = accountId },
                };

                var id = qbService.Add(entity);
                return id.Id;
            }
            catch (Exception ex)
            {
                string errorMsg = string.Empty;
                if (ex.InnerException != null)
                    errorMsg += $"{ex.InnerException.Message} ";
                else
                    errorMsg += ex.Message;

                throw new Exception(errorMsg, ex);
            }
        }

        #endregion

        #region Purchase

        #region Old

        //public string InsertPurchaseOrder(ServiceContext context, SyncOrder syncOrder)
        //{
        //    try
        //    {
        //        var payments = GetPaymentMethodsList(context, syncOrder.Coin);
        //        string paymentMethodId = payments.Find(i => string.Equals(i.Name, syncOrder.Coin, StringComparison.OrdinalIgnoreCase))?.Id;
        //        if (string.IsNullOrEmpty(paymentMethodId))
        //            paymentMethodId = CreatePaymentMethod(context, syncOrder.Coin);

        //        var accounts = GetCategoriesList(context, accountSubType: UndepositedFunds);
        //        string accountId = accounts.Find(i => string.Equals(i.AccountSubType, UndepositedFunds))?.Id;
        //        if (string.IsNullOrEmpty(accountId))
        //        {
        //            // we can't create this account it should be default  - https://quickbooks.intuit.com/community/Reports-and-accounting/How-do-I-create-a-new-Undeposited-Funds-account/td-p/183068
        //            //accountId = InsertAccount(context, "UndepositedFunds");
        //            throw new Exception($"not found [Other Current Assets] account, with Detail Type -[{UndepositedFunds}]");
        //        }

        //        var accountsFees = GetCategoriesList(context, name: "Bank Charges & Fees");
        //        string accountFeeId = accountsFees.Find(i => string.Equals(i.AccountSubType, "Bank Charges & Fees"))?.Id;
        //        if (string.IsNullOrEmpty(accountFeeId))
        //        {
        //            // we can't create this account it should be default  - https://quickbooks.intuit.com/community/Reports-and-accounting/How-do-I-create-a-new-Undeposited-Funds-account/td-p/183068
        //            //accountId = InsertAccount(context, "UndepositedFunds");
        //            throw new Exception($"not found [Other Current Assets] account, with Detail Type -[{"Bank Charges & Fees"}]");
        //        }


        //        //var customers = GetCustomersList(context, syncOrder.Coin);
        //        //string customerId = customers.Find(i => string.Equals(i.DisplayName, syncOrder.Coin))?.Id;
        //        //if (string.IsNullOrEmpty(customerId))
        //        //    customerId = InsertCustomer(context, syncOrder.Coin);

        //        List<Line> lines = new List<Line>();
        //        int counter = 1;

        //        #region Items

        //        foreach (var lineInfo in syncOrder.OrderItems)
        //        {
        //            Line line = new Line();
        //            line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
        //            line.DetailTypeSpecified = true;
        //            line.Amount = lineInfo.Amount;
        //            line.AmountSpecified = true;
        //            line.Description = lineInfo.Description;

        //            AccountBasedExpenseLineDetail lineDetail = new AccountBasedExpenseLineDetail();
        //            lineDetail.AccountRef = new ReferenceType { Value = syncOrder.Customer.AccountingCategory };
        //            lineDetail.BillableStatus = BillableStatusEnum.NotBillable;
        //            lineDetail.BillableStatusSpecified = true;
        //            line.AnyIntuitObject = lineDetail;
        //            lines.Add(line);
        //        }

        //        #endregion

        //        #region Discount

        //        if (syncOrder.Discount > 0)
        //        {
        //            string discountItemId = FindItemBySku(context, Discount);
        //            if (string.IsNullOrEmpty(discountItemId))
        //                discountItemId = InsertCustomItem(context, Discount, Discount, accountId);

        //            Line line = new Line();

        //            line.DetailType = LineDetailTypeEnum.ItemBasedExpenseLineDetail;
        //            line.DetailTypeSpecified = true;
        //            line.LineNum = counter.ToString();
        //            line.Amount = syncOrder.Discount;
        //            line.AmountSpecified = true;
        //            line.Description = Discount;

        //            line.AnyIntuitObject = new ItemBasedExpenseLineDetail
        //            {
        //                ItemRef = new ReferenceType { Value = discountItemId },
        //                Qty = 1,
        //                QtySpecified = true
        //            };

        //            counter++;
        //            lines.Add(line);
        //        }

        //        #endregion

        //        #region Shipping

        //        if (syncOrder.Shipping > 0)
        //        {
        //            string shippingItemId = FindItemBySku(context, Shipping);
        //            if (string.IsNullOrEmpty(shippingItemId))
        //                shippingItemId = InsertCustomItem(context, Shipping, Shipping, accountId);

        //            Line line = new Line();

        //            line.DetailType = LineDetailTypeEnum.ItemBasedExpenseLineDetail;
        //            line.DetailTypeSpecified = true;
        //            line.LineNum = counter.ToString();
        //            line.Amount = syncOrder.Shipping;
        //            line.AmountSpecified = true;
        //            line.Description = Shipping;

        //            line.AnyIntuitObject = new ItemBasedExpenseLineDetail
        //            {
        //                ItemRef = new ReferenceType { Value = shippingItemId },
        //                Qty = 1,
        //                QtySpecified = true
        //            };

        //            counter++;
        //            lines.Add(line);
        //        }

        //        #endregion

        //        #region NetworkFee

        //        if (syncOrder.NetworkFee > 0)
        //        {
        //            string networkFee = FindItemBySku(context, NetworkFee);
        //            if (string.IsNullOrEmpty(networkFee))
        //                networkFee = InsertCustomItem(context, NetworkFee, NetworkFee, accountId); // map on bank account

        //            Line line = new Line();

        //            line.DetailType = LineDetailTypeEnum.ItemBasedExpenseLineDetail;
        //            line.DetailTypeSpecified = true;
        //            line.LineNum = counter.ToString();
        //            line.Amount = syncOrder.NetworkFee;
        //            line.AmountSpecified = true;
        //            line.Description = NetworkFee;

        //            line.AnyIntuitObject = new ItemBasedExpenseLineDetail
        //            {
        //                ItemRef = new ReferenceType { Value = networkFee },
        //                Qty = 1,
        //                QtySpecified = true
        //            };

        //            counter++;
        //            lines.Add(line);
        //        }

        //        #endregion

        //        #region Tax

        //        if (syncOrder.Tax > 0)
        //        {
        //            string taxItemId = FindItemBySku(context, Tax);
        //            if (string.IsNullOrEmpty(taxItemId))
        //                taxItemId = InsertCustomItem(context, Tax, Tax, accountId);

        //            Line line = new Line();

        //            line.DetailType = LineDetailTypeEnum.ItemBasedExpenseLineDetail;
        //            line.DetailTypeSpecified = true;
        //            line.LineNum = counter.ToString();
        //            line.Amount = syncOrder.Tax;
        //            line.AmountSpecified = true;
        //            line.Description = Tax;

        //            line.AnyIntuitObject = new ItemBasedExpenseLineDetail
        //            {
        //                ItemRef = new ReferenceType { Value = taxItemId },
        //                Qty = 1,
        //                QtySpecified = true
        //            };

        //            counter++;
        //            lines.Add(line);
        //        }

        //        #endregion

        //        #region ExchangeFee

        //        if (syncOrder.ExchangeFee > 0)
        //        {
        //            //formula - SubTotal() + Tax + Shipping - Discount

        //            string exchangeFeeId = FindItemBySku(context, TransferFee);
        //            if (string.IsNullOrEmpty(exchangeFeeId))
        //                exchangeFeeId = InsertCustomItem(context, TransferFee, TransferFee, accountId); // map on bank account

        //            Line line = new Line();

        //            line.DetailType = LineDetailTypeEnum.ItemBasedExpenseLineDetail;
        //            line.DetailTypeSpecified = true;
        //            line.LineNum = counter.ToString();
        //            line.Amount = (syncOrder.OrderItems.Sum(i => i.Amount) + syncOrder.Tax - syncOrder.Discount) / 100 * syncOrder.ExchangeFee;
        //            line.AmountSpecified = true;
        //            line.Description = TransferFee;

        //            line.AnyIntuitObject = new ItemBasedExpenseLineDetail
        //            {
        //                ItemRef = new ReferenceType { Value = exchangeFeeId },
        //                Qty = 1,
        //                QtySpecified = true
        //            };

        //            counter++;
        //            lines.Add(line);
        //        }

        //        #endregion

        //        DataService qbService = new DataService(context);
        //        Intuit.Ipp.Data.Purchase entity = new Intuit.Ipp.Data.Purchase()
        //        {
        //            AccountRef = new ReferenceType { Value = accountId },
        //            Line = lines.ToArray(),
        //            EntityRef = new ReferenceType { Value = syncOrder.Customer.AccountingVendor },
        //            PaymentTypeSpecified = true,
        //            PaymentType = PaymentTypeEnum.Cash,
        //            PaymentMethodRef = new ReferenceType { Value = paymentMethodId },
        //            Credit = false,
        //            CreditSpecified = true,
        //            PrintStatus = PrintStatusEnum.NotSet,
        //            PrintStatusSpecified = true,
        //            TxnDate = syncOrder.OrderDate,
        //            sparseSpecified = true,
        //        };

        //        var id = qbService.Add(entity);

        //        return id.Id;
        //    }
        //    catch (Exception ex)
        //    {
        //        string errorMsg = string.Empty;
        //        if (ex.InnerException != null)
        //            errorMsg += $"{ex.InnerException.Message} ";
        //        else
        //            errorMsg += ex.Message;

        //        throw new Exception(errorMsg, ex);
        //    }
        //}

        #endregion

        public string InsertPurchaseOrder(ServiceContext context, SyncOrder syncOrder)
        {
            try
            {
                var payments = GetPaymentMethodsList(context, syncOrder.Coin);
                string paymentMethodId = payments.Find(i => string.Equals(i.Name, syncOrder.Coin, StringComparison.OrdinalIgnoreCase))?.Id;
                if (string.IsNullOrEmpty(paymentMethodId))
                    paymentMethodId = CreatePaymentMethod(context, syncOrder.Coin);

                var accounts = GetCategoriesList(context,
                    names: new List<string> {CashOnHand, Discount, Tax, ExchangeFee, TransferFee});

                string accountId = accounts.Find(i => string.Equals(i.Name, CashOnHand))?.Id;
                if (string.IsNullOrEmpty(accountId))
                {
                    accountId = InsertAccount(context, AccountTypeEnum.Bank, AccountClassificationEnum.Asset, CashOnHand, CashOnHandSubType);
                }

                List<Line> lines = new List<Line>();
                int counter = 1;

                #region Items

                foreach (var lineInfo in syncOrder.OrderItems)
                {
                    Line line = new Line();
                    line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
                    line.DetailTypeSpecified = true;
                    line.Amount = lineInfo.Amount;
                    line.AmountSpecified = true;
                    line.Description = lineInfo.Description;

                    AccountBasedExpenseLineDetail lineDetail = new AccountBasedExpenseLineDetail();
                    lineDetail.AccountRef = new ReferenceType { Value = syncOrder.Customer.AccountingCategory };
                    lineDetail.BillableStatus = BillableStatusEnum.NotBillable;
                    lineDetail.BillableStatusSpecified = true;
                    line.AnyIntuitObject = lineDetail;
                    lines.Add(line);
                }

                #endregion

                #region Discount

                if (syncOrder.Discount != 0)
                {
                    string discountFeeAccountId = accounts.Find(i => string.Equals(i.Name, Discount))?.Id;
                    if (string.IsNullOrEmpty(discountFeeAccountId))
                    {
                        discountFeeAccountId = InsertAccount(context, AccountTypeEnum.Expense, AccountClassificationEnum.Expense, Discount, BankChargesSubType);
                    }

                    Line line = new Line();
                    line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
                    line.DetailTypeSpecified = true;
                    line.Amount = syncOrder.Discount;
                    line.AmountSpecified = true;
                    line.Description = Discount;

                    AccountBasedExpenseLineDetail lineDetail = new AccountBasedExpenseLineDetail();
                    lineDetail.AccountRef = new ReferenceType { Value = discountFeeAccountId };
                    lineDetail.BillableStatus = BillableStatusEnum.NotBillable;
                    lineDetail.BillableStatusSpecified = true;
                    line.AnyIntuitObject = lineDetail;
                    lines.Add(line);
                }

                #endregion

                #region Shipping

                if (syncOrder.Shipping > 0)
                {
                    string shippingFeeAccountId = accounts.Find(i => string.Equals(i.Name, Shipping))?.Id;
                    if (string.IsNullOrEmpty(shippingFeeAccountId))
                    {
                        shippingFeeAccountId = InsertAccount(context, AccountTypeEnum.Expense, AccountClassificationEnum.Expense, Shipping, BankChargesSubType);
                    }

                    Line line = new Line();
                    line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
                    line.DetailTypeSpecified = true;
                    line.Amount = syncOrder.Shipping;
                    line.AmountSpecified = true;
                    line.Description = Shipping;

                    AccountBasedExpenseLineDetail lineDetail = new AccountBasedExpenseLineDetail();
                    lineDetail.AccountRef = new ReferenceType { Value = shippingFeeAccountId };
                    lineDetail.BillableStatus = BillableStatusEnum.NotBillable;
                    lineDetail.BillableStatusSpecified = true;
                    line.AnyIntuitObject = lineDetail;
                    lines.Add(line);
                }

                #endregion

                #region NetworkFee

                if (syncOrder.NetworkFee > 0)
                {
                    string transferFeeAccountId = accounts.Find(i => string.Equals(i.Name, TransferFee))?.Id;
                    if (string.IsNullOrEmpty(transferFeeAccountId))
                    {
                        transferFeeAccountId = InsertAccount(context, AccountTypeEnum.Expense, AccountClassificationEnum.Expense, TransferFee, BankChargesSubType);
                    }

                    Line line = new Line();
                    line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
                    line.DetailTypeSpecified = true;
                    line.Amount = syncOrder.NetworkFee;
                    line.AmountSpecified = true;
                    line.Description = TransferFee;

                    AccountBasedExpenseLineDetail lineDetail = new AccountBasedExpenseLineDetail();
                    lineDetail.AccountRef = new ReferenceType { Value = transferFeeAccountId };
                    lineDetail.BillableStatus = BillableStatusEnum.NotBillable;
                    lineDetail.BillableStatusSpecified = true;
                    line.AnyIntuitObject = lineDetail;
                    lines.Add(line);
                }

                #endregion

                #region Tax

                if (syncOrder.Tax > 0)
                {
                    string taxAccountId = accounts.Find(i => string.Equals(i.Name, Tax))?.Id;
                    if (string.IsNullOrEmpty(taxAccountId))
                    {
                        taxAccountId = InsertAccount(context, AccountTypeEnum.Expense, AccountClassificationEnum.Expense, Tax, BankChargesSubType);
                    }

                    Line line = new Line();
                    line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
                    line.DetailTypeSpecified = true;
                    line.Amount = syncOrder.Tax;
                    line.AmountSpecified = true;
                    line.Description = Tax;

                    AccountBasedExpenseLineDetail lineDetail = new AccountBasedExpenseLineDetail();
                    lineDetail.AccountRef = new ReferenceType { Value = taxAccountId };
                    lineDetail.BillableStatus = BillableStatusEnum.NotBillable;
                    lineDetail.BillableStatusSpecified = true;
                    line.AnyIntuitObject = lineDetail;
                    lines.Add(line);
                }

                #endregion

                #region ExchangeFee

                if (syncOrder.ExchangeFee > 0)
                {
                    //formula - SubTotal() + Tax + Shipping - Discount

                    string exchangeFeeAccountId = accounts.Find(i => string.Equals(i.Name, ExchangeFee))?.Id;
                    if (string.IsNullOrEmpty(exchangeFeeAccountId))
                    {
                        exchangeFeeAccountId = InsertAccount(context, AccountTypeEnum.Expense, AccountClassificationEnum.Expense, ExchangeFee, BankChargesSubType);
                    }

                    Line line = new Line();
                    line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
                    line.DetailTypeSpecified = true;
                    line.Amount = (syncOrder.OrderItems.Sum(i => i.Amount) + syncOrder.Tax - syncOrder.Discount) / 100 * syncOrder.ExchangeFee;
                    line.AmountSpecified = true;
                    line.Description = ExchangeFee;

                    AccountBasedExpenseLineDetail lineDetail = new AccountBasedExpenseLineDetail();
                    lineDetail.AccountRef = new ReferenceType { Value = exchangeFeeAccountId };
                    lineDetail.BillableStatus = BillableStatusEnum.NotBillable;
                    lineDetail.BillableStatusSpecified = true;
                    line.AnyIntuitObject = lineDetail;
                    lines.Add(line);
                }

                #endregion

                DataService qbService = new DataService(context);
                Intuit.Ipp.Data.Purchase entity = new Intuit.Ipp.Data.Purchase()
                {
                    AccountRef = new ReferenceType { Value = accountId },
                    Line = lines.ToArray(),
                    EntityRef = new ReferenceType { Value = syncOrder.Customer.AccountingVendor },
                    PaymentTypeSpecified = true,
                    PaymentType = PaymentTypeEnum.Cash,
                    PaymentMethodRef = new ReferenceType { Value = paymentMethodId },
                    Credit = false,
                    CreditSpecified = true,
                    PrintStatus = PrintStatusEnum.NotSet,
                    PrintStatusSpecified = true,
                    TxnDate = syncOrder.OrderDate,
                    sparseSpecified = true,
                };

                var id = qbService.Add(entity);

                return id.Id;
            }
            catch (Exception ex)
            {
                string errorMsg = string.Empty;
                if (ex.InnerException != null)
                    errorMsg += $"{ex.InnerException.Message} ";
                else
                    errorMsg += ex.Message;

                throw new Exception(errorMsg, ex);
            }
        }

        #endregion

        #region Payements


        #region Get

        public List<QbPaymentMethod> GetPaymentMethodsList(ServiceContext context, string name = "")
        {
            var methodsList = new List<QbPaymentMethod>();

            var cmd = "SELECT * FROM PaymentMethod";

            if (!string.IsNullOrEmpty(name))
                cmd += $" WHERE Name = '{name}'";

            int countIteration = GetCountIteration<PaymentMethod>(context, "PaymentMethod");

            for (int i = 1; i <= countIteration + 1; i++)
            {
                var cmdBld = BuildCmd(cmd, i);

                QueryService<PaymentMethod> entityQuery = new QueryService<PaymentMethod>(context);
                List<PaymentMethod> qbPaymentMethods = entityQuery.ExecuteIdsQuery(cmdBld).ToList<PaymentMethod>();

                foreach (PaymentMethod qbItem in qbPaymentMethods)
                {
                    var item = new QbPaymentMethod
                    {
                        Id = qbItem.Id,
                        Name = qbItem.Name
                    };
                    methodsList.Add(item);
                }
            }

            return methodsList;
        }

        #endregion

        #region Insert

        public string InsertPayment(ServiceContext context, SyncOrder syncOrder)
        {
            try
            {
                var payments = GetPaymentMethodsList(context, syncOrder.Coin);
                string paymentMethodId = payments.Find(i => string.Equals(i.Name, syncOrder.Coin, StringComparison.OrdinalIgnoreCase))?.Id;
                if (string.IsNullOrEmpty(paymentMethodId))
                    paymentMethodId = CreatePaymentMethod(context, syncOrder.Coin);

                var accounts = GetCategoriesList(context, name: CashOnHand);
                string accountId = accounts.Find(i => string.Equals(i.Name, CashOnHand))?.Id;
                if (string.IsNullOrEmpty(accountId))
                {
                    accountId = InsertAccount(context, AccountTypeEnum.Bank, AccountClassificationEnum.Asset, CashOnHand, CashOnHandSubType);
                }

                string customerId = string.Empty;
                if (string.IsNullOrEmpty(syncOrder.Customer.AccountingCustomer))
                {
                    var customers = GetCustomersList(context, syncOrder.Coin);
                    customerId = customers.Find(i => string.Equals(i.DisplayName, syncOrder.Coin))?.Id;
                    if (string.IsNullOrEmpty(customerId))
                    {
                        customerId = InsertCustomer(context, syncOrder.Coin);
                        syncOrder.Customer.AccountingCustomer = customerId;
                        syncOrder.Customer.AccountingCustomerUpdated = true;
                    }
                }

                DataService qbService = new DataService(context);
                Intuit.Ipp.Data.Payment entity = new Intuit.Ipp.Data.Payment()
                {
                    TotalAmt = syncOrder.OrderItems.Sum(i => i.Amount),
                    TotalAmtSpecified = true,

                    CustomerRef = new ReferenceType { Value = customerId },
                    PaymentMethodRef = new ReferenceType { Value = paymentMethodId },
                    DepositToAccountRef = new ReferenceType { Value = accountId },
                };

                var id = qbService.Add(entity);
                return id.Id;
            }
            catch (Exception ex)
            {
                string errorMsg = string.Empty;
                if (ex.InnerException != null)
                    errorMsg += $"{ex.InnerException.Message} ";
                else
                    errorMsg += ex.Message;

                throw new Exception(errorMsg, ex);
            }
        }

        private string CreatePaymentMethod(ServiceContext context, string name)
        {
            DataService qbService = new DataService(context);
            Intuit.Ipp.Data.PaymentMethod entity = new Intuit.Ipp.Data.PaymentMethod()
            {
                Name = name,
                Active = true,
                ActiveSpecified = true,
            };

            var id = qbService.Add(entity);
            return id.Id;
        }

        #endregion


        #endregion

        #region Help Methods

        private static int GetCountIteration<T>(ServiceContext context, string table)
        {
            QueryService<T> entityQuery = new QueryService<T>(context);

            int count = entityQuery.ExecuteIdsQuery($"select Count(*) from {table}").Count();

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
