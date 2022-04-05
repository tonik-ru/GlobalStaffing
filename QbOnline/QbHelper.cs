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
        //private const string Shipping = "Shipping";
        //private const string NetworkFee = "NetworkFee";
        //private const string Tax = "Tax";

        #endregion

        private const int CustomerNameLength = 25;

        private const string Discount = "Discount";
        private const string TransferFee = "Transfer Fee";
        private const string Shipping = "Shipping Fee";
        private const string ExchangeFee = "Exchange Fee";
        private const string Tax = "Tax";
        private const string IncomeItem = "Incoming";
        private const string IncomeItemService = "Service";
        private const string DestinationProfileDesc = "Coinbase Withdrawal";
        private const string DestinationProfileVendor = "Coinbase";
        private const string SaleAccount = "Sales";
        private const string SalesOfProductIncomeSubType = "SalesOfProductIncome";
        private const string CashOnHandSubType = "CashOnHand";
        private const string BankChargesSubType = "BankCharges";
        private const string UndepositedFunds = "UndepositedFunds";

        private const string Coins = "Coins";
        private const string DefaultEmail = "alex@globalstaffing.io";

        //Production Igor
        private const string ClientIdProduction = "BBrOVkari6yG9ib18ZMLSBLxIVpGAJgEZWu8ZDBc9BcvYD9fO5";
        private const string ClientSecretProduction = "ImaOfIRnd4QyYmaaEMANfVyxViIeWDsuGEgOMxVX";

        //sandbox
        private const string ClientIdSandBox = "BBgZ4qldV3x8bl7lKqj25Utst4NUFvYmRORJVuh51wMyu4VFQs";
        private const string ClientSecretSandBox = "SXZpcy91ceb6JZLMzUBAUD75a7I4P71bcGa6GWnk";

        //private const string RedirectUrl = "https://developer.intuit.com/v2/OAuth2Playground/RedirectUrl";
        private const string RedirectUrlProduction = "https://portal.globalstaffing.io/qbToken.aspx";
        private const string RedirectUrlSandbox = "https://developer.intuit.com/v2/OAuth2Playground/RedirectUrl";
        private const string Scope = "com.intuit.quickbooks.accounting";
        private const string SandboxUrl = "https://sandbox-quickbooks.api.intuit.com/";
        private const string ProductionUrl = "https://quickbooks.api.intuit.com/";

        #endregion

        #region Authorization

        public ServiceContext InitializeQBOServiceContextUsingOAuth(QBOnlineClient qbOnlineClient)
        {
            try
            {
                OAuth2RequestValidator reqValidator = new OAuth2RequestValidator(qbOnlineClient?.AccessToken);
                ServiceContext context = new ServiceContext(qbOnlineClient?.AccessToken,
                    ((ClientConfiguration)qbOnlineClient.Configuration).RealmId, IntuitServicesType.QBO, reqValidator, QbMain.InitializeProxy(qbOnlineClient.ProxyString));
                //context.IppConfiguration.MinorVersion = new MinorVersion(){Qbo = "21"};
                //var ip = context.CheckProxyIp();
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
                var client = new QBOnlineClient(new RequestFactory(), сlientConfiguration);
                client.GetCurrentToken(qbToken);

                return client.RefreshToken;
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

        public string GetTokenWithCode(string companyId, string code, string proxySting = "")
        {
            try
            {
                ClientConfiguration сlientConfiguration = GetClientConfig(companyId);
                var client = new QBOnlineClient(new RequestFactory(), сlientConfiguration, proxySting);

                client?.GetToken(new NameValueCollection
                {
                    {"code", code},
                    {"grant_type", "authorization_code"}
                });

                client.GetCurrentToken(client.RefreshToken);

                return client.RefreshToken;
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
                RedirectUri = isSandbox != null && isSandbox == "1" ? RedirectUrlSandbox : RedirectUrlProduction,
                Scope = Scope,
                RealmId = companyId
            };
        }

        #endregion

        #region Vendors


        #region Get

        public List<QbVendor> GetVendors(ServiceContext context, string name = "")
        {
            var itemsList = new List<QbVendor>();
            var cmd = "SELECT * FROM Vendor";

            if (!string.IsNullOrEmpty(name))
                cmd += $" WHERE DisplayName = '{name.PrepareForSql()}'";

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

        #region Insert

        public string CreateVendor(ServiceContext context, string name, string companyName = "", string phone = "", string country = "", string city = "",
            string state = "", string zip = "", string address1 = "", string address2 = "")
        {
            try
            {
                DataService qbService = new DataService(context);
                Intuit.Ipp.Data.Vendor entity = new Intuit.Ipp.Data.Vendor()
                {
                    ShipAddr = new PhysicalAddress()
                    {
                        City = city.PrepareForSql(),
                        Country = country.PrepareForSql(),
                        CountrySubDivisionCode = state.PrepareForSql(),
                        PostalCode = zip.PrepareForSql(),
                        Line1 = address1.PrepareForSql(),
                        Line2 = address2.PrepareForSql()
                    },
                    BillAddr = new PhysicalAddress
                    {
                        City = city.PrepareForSql(),
                        Country = country.PrepareForSql(),
                        CountrySubDivisionCode = state.PrepareForSql(),
                        PostalCode = zip.PrepareForSql(),
                        Line1 = address1.PrepareForSql(),
                        Line2 = address2.PrepareForSql()
                    },
                    PrimaryPhone = new TelephoneNumber
                    {
                        FreeFormNumber = phone.PrepareForSql()
                    },
                    Title = name.PrepareForSql(),
                    CompanyName = companyName.PrepareForSql(),
                    Active = true,
                    ActiveSpecified = true,
                };

                var id = qbService.Add(entity);
                return id.Id;
            }
            catch (Intuit.Ipp.Exception.ValidationException ex)
            {
                throw new Exception(ex.Message, ex);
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


        #endregion

        #region Categories Account Customers


        #region Get

        public List<QbCustomer> GetCustomersList(ServiceContext context, string name = "")
        {
            var customers = new List<QbCustomer>();

            var cmd = "SELECT * FROM Customer";

            if (!string.IsNullOrEmpty(name))
                cmd += $" WHERE DisplayName = '{name.PrepareForSql()}'";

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
                cmd += $" AND Name = '{name.PrepareForSql()}'";

            if (!string.IsNullOrEmpty(accountSubType))
                cmd += $" AND AccountSubType = '{accountSubType}'";

            if (names != null)
            {
                var namesForIn = string.Join(",", names.Select(i => $"'{i}'"));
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

        private string InsertCustomer(ServiceContext context, string name
            , string email = "", string company = "", string address1 = "", string address2 = "", string city = ""
            , string state = "", string country = "", string zip = "", string phone = "")
        {
            DataService qbService = new DataService(context);

            bool someAddress = false || (!string.IsNullOrEmpty(address1) || !string.IsNullOrEmpty(address2) || !string.IsNullOrEmpty(city)
                                         || !string.IsNullOrEmpty(state) || !string.IsNullOrEmpty(country) || !string.IsNullOrEmpty(zip));

            Intuit.Ipp.Data.Customer entity = new Intuit.Ipp.Data.Customer()
            {
                DisplayName = name.PrepareForSql().Truncate(CustomerNameLength),
                //GivenName = customer.GivenName.PrepareForSql().Truncate(CustomerNameLength),
                //FamilyName = customer.FamilyName.PrepareForSql().Truncate(CustomerNameLength),
                //MiddleName = customer.MiddleName.PrepareForSql().Truncate(CustomerNameLength),
                CompanyName = string.IsNullOrEmpty(email) ? null : company.PrepareForSql(),
                PrimaryEmailAddr = string.IsNullOrEmpty(email) ? null : new EmailAddress() { Address = email.PrepareForSql() },
                ShipAddr = !someAddress ? null : new PhysicalAddress()
                {
                    Country = string.IsNullOrEmpty(country) ? null : country.PrepareForSql(),
                    CountrySubDivisionCode = string.IsNullOrEmpty(state) ? null : state.PrepareForSql(),
                    City = string.IsNullOrEmpty(city) ? null : city.PrepareForSql(),
                    Line1 = string.IsNullOrEmpty(address1) ? null : address1.PrepareForSql(),
                    Line2 = string.IsNullOrEmpty(address2) ? null : address2.PrepareForSql(),
                    PostalCode = string.IsNullOrEmpty(zip) ? null : zip.PrepareForSql(),
                },
                BillAddr = !someAddress ? null : new PhysicalAddress()
                {
                    Country = string.IsNullOrEmpty(country) ? null : country.PrepareForSql(),
                    CountrySubDivisionCode = string.IsNullOrEmpty(state) ? null : state.PrepareForSql(),
                    City = string.IsNullOrEmpty(city) ? null : city.PrepareForSql(),
                    Line1 = string.IsNullOrEmpty(address1) ? null : address1.PrepareForSql(),
                    Line2 = string.IsNullOrEmpty(address2) ? null : address2.PrepareForSql(),
                    PostalCode = string.IsNullOrEmpty(zip) ? null : zip.PrepareForSql(),
                },
                PrimaryPhone = string.IsNullOrEmpty(email) ? null : new TelephoneNumber
                {
                    FreeFormNumber = phone.PrepareForSql()
                }
            };

            var id = qbService.Add(entity);
            return id.Id;
        }

        public string InsertAccount(ServiceContext context, AccountTypeEnum accountType, string name, AccountClassificationEnum classification = AccountClassificationEnum.Revenue, string accountSubType = "")
        {
            try
            {
                DataService qbService = new DataService(context);

                Intuit.Ipp.Data.Account entity = new Intuit.Ipp.Data.Account()
                {
                    Name = name.PrepareForSql(),
                    AccountType = accountType,
                    AccountTypeSpecified = true,
                    AccountSubType = !string.IsNullOrEmpty(accountSubType) ? accountSubType : null,
                    Classification = classification,
                    ClassificationSpecified = true
                };

                var id = qbService.Add(entity);
                return id.Id;
            }
            catch (Intuit.Ipp.Exception.ValidationException ex)
            {
                throw new Exception(ex.Message, ex);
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


        #endregion

        #region Products


        #region Get

        private string FindItemBySku(ServiceContext context, string productSku)
        {
            var cmd = $"SELECT Id FROM Item WHERE Name = '{productSku.PrepareForSql()}'";

            QueryService<Item> entityQueryIntentory = new QueryService<Item>(context);
            List<Item> items = entityQueryIntentory.ExecuteIdsQuery(cmd).ToList<Item>();

            if (items.Any())
                return items[0].Id;

            return null;
        }

        #endregion

        #region Insert

        private string InsertCustomItem(ServiceContext context, ItemTypeEnum type, string name, string description, string accountId)
        {
            DataService qbService = new DataService(context);

            Intuit.Ipp.Data.Item entity = new Intuit.Ipp.Data.Item
            {
                Name = name.PrepareForSql(),
                Type = type,
                TypeSpecified = true,
                IncomeAccountRef = new ReferenceType() { Value = accountId },
                Description = description.PrepareForSql(),
                sparseSpecified = true,
            };

            var id = qbService.Add(entity);

            return id.Id;
        }

        #endregion


        #endregion

        #region Sales Receipt


        #region Insert

        public string InsertSalesReceipt(ServiceContext context, SyncOrder syncOrder)
        {
            try
            {
                var payments = GetPaymentMethodsList(context, syncOrder.Coin);
                string paymentMethodId = payments.Find(i => string.Equals(i.Name, syncOrder.Coin, StringComparison.OrdinalIgnoreCase))?.Id;
                if (string.IsNullOrEmpty(paymentMethodId))
                    paymentMethodId = CreatePaymentMethod(context, syncOrder.Coin);

                var accounts = GetCategoriesList(context,
                    names: new List<string> { Coins, SaleAccount });

                string accountId = accounts.Find(i => string.Equals(i.Name, Coins))?.Id;
                if (string.IsNullOrEmpty(accountId))
                {
                    accountId = InsertAccount(context, AccountTypeEnum.Bank, Coins, AccountClassificationEnum.Asset, CashOnHandSubType);
                }

                string salesAccountId;
                if (!string.IsNullOrEmpty(syncOrder.Customer.AccountingCategory))
                {
                    salesAccountId = syncOrder.Customer.AccountingCategory;
                }
                else
                {
                    salesAccountId = accounts.Find(i => string.Equals(i.Name, SaleAccount))?.Id;
                    if (string.IsNullOrEmpty(salesAccountId))
                    {
                        salesAccountId = InsertAccount(context, AccountTypeEnum.Income, SaleAccount, AccountClassificationEnum.Asset, SalesOfProductIncomeSubType);
                    }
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
                    lineItemId = InsertCustomItem(context, ItemTypeEnum.NonInventory, IncomeItem, IncomeItem, salesAccountId);

                Line line = new Line();
                line.LineNum = counter.ToString();
                line.DetailType = LineDetailTypeEnum.SalesItemLineDetail;
                line.DetailTypeSpecified = true;
                line.Amount = syncOrder.OrderItems.Sum(i => i.Amount) + syncOrder.Tax + syncOrder.Shipping - syncOrder.Discount;
                line.AmountSpecified = true;
                line.Description = IncomeItem;

                SalesItemLineDetail lineDetail = new SalesItemLineDetail();
                lineDetail.ItemRef = new ReferenceType { name = IncomeItem, Value = lineItemId };
                lineDetail.Qty = 1;
                lineDetail.QtySpecified = true;
                line.AnyIntuitObject = lineDetail;
                lines.Add(line);

                #endregion

                DataService qbService = new DataService(context);
                Intuit.Ipp.Data.SalesReceipt entity = new Intuit.Ipp.Data.SalesReceipt
                {
                    Line = lines.ToArray(),
                    //BillEmail = new EmailAddress { Address = DefaultEmail },
                    TotalAmt = syncOrder.OrderItems.Sum(i => i.Amount) + syncOrder.Tax + syncOrder.Shipping - syncOrder.Discount,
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
            catch (Intuit.Ipp.Exception.ValidationException ex)
            {
                throw new Exception(ex.Message, ex);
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

        public string InsertSalesReceiptDestinationProfile(ServiceContext context, SyncOrder syncOrder)
        {
            try
            {
                var payments = GetPaymentMethodsList(context, syncOrder.Coin);
                string paymentMethodId = payments.Find(i => string.Equals(i.Name, syncOrder.Coin, StringComparison.OrdinalIgnoreCase))?.Id;
                if (string.IsNullOrEmpty(paymentMethodId))
                    paymentMethodId = CreatePaymentMethod(context, syncOrder.Coin);

                var accounts = GetCategoriesList(context,
                    names: new List<string> { Coins, SaleAccount });

                var accountsSub = GetCategoriesList(context, accountSubType: UndepositedFunds);
                string accountId = accountsSub.Find(i => string.Equals(i.AccountSubType, UndepositedFunds))?.Id;
                if (string.IsNullOrEmpty(accountId))
                {
                    // we can't create this account it should be default  - https://quickbooks.intuit.com/community/Reports-and-accounting/How-do-I-create-a-new-Undeposited-Funds-account/td-p/183068
                    //accountId = InsertAccount(context, "UndepositedFunds");
                    throw new Exception($"not found [Other Current Assets] account, with Detail Type -[{UndepositedFunds}]");
                }

                string salesAccountId = accounts.Find(i => string.Equals(i.Name, SaleAccount))?.Id;
                if (string.IsNullOrEmpty(salesAccountId))
                {
                    salesAccountId = InsertAccount(context, AccountTypeEnum.Income, SaleAccount, AccountClassificationEnum.Asset, SalesOfProductIncomeSubType);
                }

                var customers = GetCustomersList(context, syncOrder.Customer.Name);
                string customerId = customers.Find(i => string.Equals(i.DisplayName, syncOrder.Customer.Name))?.Id;
                if (string.IsNullOrEmpty(customerId))
                {
                    customerId = InsertCustomer(context, syncOrder.Customer.Name, syncOrder.Customer.Email, syncOrder.Customer.Company
                        , syncOrder.Customer.Address1, syncOrder.Customer.Address2, syncOrder.Customer.City, syncOrder.Customer.State
                        , syncOrder.Customer.Country, syncOrder.Customer.Zip, syncOrder.Customer.Phone);
                    //syncOrder.Customer.AccountingCustomer = customerId;
                    //syncOrder.Customer.AccountingCustomerUpdated = true;
                }

                List<Line> lines = new List<Line>();
                int counter = 1;

                #region Items

                string lineItemId = FindItemBySku(context, IncomeItemService);
                if (string.IsNullOrEmpty(lineItemId))
                    lineItemId = InsertCustomItem(context, ItemTypeEnum.Service, IncomeItemService, IncomeItemService, salesAccountId);

                Line line = new Line();
                line.LineNum = counter.ToString();
                line.DetailType = LineDetailTypeEnum.SalesItemLineDetail;
                line.DetailTypeSpecified = true;
                line.Amount = syncOrder.OrderItems.Sum(i => i.Amount) + syncOrder.Tax + syncOrder.Shipping - syncOrder.Discount;
                line.AmountSpecified = true;
                line.Description = syncOrder.OrderItems.First().Description.PrepareForSql();

                SalesItemLineDetail lineDetail = new SalesItemLineDetail();
                lineDetail.ItemRef = new ReferenceType { name = IncomeItemService, Value = lineItemId };
                lineDetail.Qty = 1;
                lineDetail.QtySpecified = true;
                line.AnyIntuitObject = lineDetail;
                lines.Add(line);

                #endregion

                DataService qbService = new DataService(context);
                Intuit.Ipp.Data.SalesReceipt entity = new Intuit.Ipp.Data.SalesReceipt
                {
                    Line = lines.ToArray(),
                    //BillEmail = new EmailAddress { Address = DefaultEmail },
                    TotalAmt = syncOrder.OrderItems.Sum(i => i.Amount) + syncOrder.Tax + syncOrder.Shipping - syncOrder.Discount,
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
            catch (Intuit.Ipp.Exception.ValidationException ex)
            {
                throw new Exception(ex.Message, ex);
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


        #endregion

        #region Invoces


        #region Get

        public List<QbInvoice> GetInvoiceList(ServiceContext context, string docNumber, DateTime startDate, DateTime endDate)
        {
            var invoices = new List<QbInvoice>();

            List<Invoice> qbInvoices = GetInvoices(context, docNumber, startDate, endDate);

            foreach (Invoice qbItem in qbInvoices)
            {
                var item = new QbInvoice
                {
                    Id = qbItem.Id,
                    DocNumber = qbItem.DocNumber,
                    PrivateNote = qbItem.PrivateNote,
                    TxnDate = qbItem.TxnDate,
                    Amount = qbItem.TotalAmt
                };

                invoices.Add(item);
            }

            return invoices;
        }

        private List<Invoice> GetInvoices(ServiceContext context, string docNumber, DateTime startDate, DateTime endDate)
        {
            var invoices = new List<Invoice>();

            string cmd;

            cmd = $"SELECT * FROM Invoice";

            if (!string.IsNullOrEmpty(docNumber))
                cmd += $" WHERE DocNumber = '{docNumber}'";
            else
                cmd += $" WHERE TxnDate  >= '{startDate:yyyy-MM-dd}' AND TxnDate <= '{endDate:yyyy-MM-dd}'";

            int countIteration = GetCountIteration<Invoice>(context, "Invoice");

            for (int i = 1; i <= countIteration + 1; i++)
            {
                var cmdBld = BuildCmd(cmd, i);

                QueryService<Invoice> entityQueryIntentory = new QueryService<Invoice>(context);
                List<Invoice> items = entityQueryIntentory.ExecuteIdsQuery(cmdBld).ToList<Invoice>();
                invoices.AddRange(items);
            }

            return invoices;
        }

        #endregion

        #region Update

        public void UpdateInvoiceNote(ServiceContext context, string docNumber, string note)
        {
            try
            {
                List<Invoice> items = GetInvoices(context, docNumber, DateTime.Now, DateTime.Now);

                Invoice itemForUpdate = items.Find(i => string.Equals(i.DocNumber, docNumber));
                if (itemForUpdate == null)
                    throw new Exception($"Invoice [{docNumber}] not found");

                DataService qbService = new DataService(context);
                Invoice entity = new Invoice
                {
                    Id = itemForUpdate.Id,
                    SyncToken = itemForUpdate.SyncToken,
                    PrivateNote = string.IsNullOrEmpty(itemForUpdate.PrivateNote) ? note : $"{itemForUpdate.PrivateNote}\n{note}",
                    sparse = true,
                    sparseSpecified = true
                };

                qbService.Update(entity);
            }
            catch (Intuit.Ipp.Exception.ValidationException ex)
            {
                throw new Exception(ex.Message, ex);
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


        #endregion

        #region Purchase


        #region Insert

        public string InsertPurchaseOrder(ServiceContext context, SyncOrder syncOrder)
        {
            try
            {
                var payments = GetPaymentMethodsList(context, syncOrder.Coin);
                string paymentMethodId = payments.Find(i => string.Equals(i.Name, syncOrder.Coin, StringComparison.OrdinalIgnoreCase))?.Id;
                if (string.IsNullOrEmpty(paymentMethodId))
                    paymentMethodId = CreatePaymentMethod(context, syncOrder.Coin);

                var accounts = GetCategoriesList(context,
                    names: new List<string> { Coins, Discount, Tax, ExchangeFee, TransferFee });

                string accountId = accounts.Find(i => string.Equals(i.Name, Coins))?.Id;
                if (string.IsNullOrEmpty(accountId))
                {
                    accountId = InsertAccount(context, AccountTypeEnum.Bank, Coins, AccountClassificationEnum.Asset, CashOnHandSubType);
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
                    line.Description = lineInfo.Description.PrepareForSql();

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
                        discountFeeAccountId = InsertAccount(context, AccountTypeEnum.Expense, Discount, AccountClassificationEnum.Expense, BankChargesSubType);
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
                        shippingFeeAccountId = InsertAccount(context, AccountTypeEnum.Expense, Shipping, AccountClassificationEnum.Expense, BankChargesSubType);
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
                        transferFeeAccountId = InsertAccount(context, AccountTypeEnum.Expense, TransferFee, AccountClassificationEnum.Expense, BankChargesSubType);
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
                        taxAccountId = InsertAccount(context, AccountTypeEnum.Expense, Tax, AccountClassificationEnum.Expense, BankChargesSubType);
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
                        exchangeFeeAccountId = InsertAccount(context, AccountTypeEnum.Expense, ExchangeFee, AccountClassificationEnum.Expense, BankChargesSubType);
                    }

                    Line line = new Line();
                    line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
                    line.DetailTypeSpecified = true;
                    line.Amount = Math.Floor((syncOrder.OrderItems.Sum(i => i.Amount) + syncOrder.Tax - syncOrder.Discount) / 100 * syncOrder.ExchangeFee * 100) / 100;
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
                Intuit.Ipp.Data.Purchase entity = new Intuit.Ipp.Data.Purchase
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
                    TxnDateSpecified = true,
                    TxnDate = syncOrder.OrderDate ?? DateTime.Today,
                    sparseSpecified = true,
                };

                var id = qbService.Add(entity);

                return id.Id;
            }
            catch (Intuit.Ipp.Exception.ValidationException ex)
            {
                throw new Exception(ex.Message, ex);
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

        public string InsertPurchaseOrderDestinationProfile(ServiceContext context, SyncOrder syncOrder)
        {
            try
            {
                var payments = GetPaymentMethodsList(context, syncOrder.Coin);
                string paymentMethodId = payments.Find(i => string.Equals(i.Name, syncOrder.Coin, StringComparison.OrdinalIgnoreCase))?.Id;
                if (string.IsNullOrEmpty(paymentMethodId))
                    paymentMethodId = CreatePaymentMethod(context, syncOrder.Coin);

                var accounts = GetCategoriesList(context,
                    names: new List<string> { Coins, SaleAccount });

                string accountId = accounts.Find(i => string.Equals(i.Name, Coins))?.Id;
                if (string.IsNullOrEmpty(accountId))
                {
                    accountId = InsertAccount(context, AccountTypeEnum.Bank, Coins, AccountClassificationEnum.Asset, CashOnHandSubType);
                }

                var vendors = GetVendors(context, DestinationProfileVendor);
                string vendorId = vendors.Find(i => string.Equals(i.Name, DestinationProfileVendor))?.Id;
                if (string.IsNullOrEmpty(vendorId))
                {
                    vendorId = CreateVendor(context, DestinationProfileVendor);
                }

                List<Line> lines = new List<Line>();
                int counter = 1;

                #region Items

                string salesAccountId = accounts.Find(i => string.Equals(i.Name, SaleAccount))?.Id;
                if (string.IsNullOrEmpty(salesAccountId))
                {
                    salesAccountId = InsertAccount(context, AccountTypeEnum.Income, SaleAccount, AccountClassificationEnum.Asset, SalesOfProductIncomeSubType);
                }

                //foreach (var lineInfo in syncOrder.OrderItems)
                //{
                Line line = new Line();
                line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
                line.DetailTypeSpecified = true;
                line.Amount = syncOrder.OrderItems.Sum(i => i.Amount) + syncOrder.Tax + syncOrder.Shipping - syncOrder.Discount;
                line.AmountSpecified = true;
                line.Description = DestinationProfileDesc;

                AccountBasedExpenseLineDetail lineDetail = new AccountBasedExpenseLineDetail();
                lineDetail.AccountRef = new ReferenceType { Value = salesAccountId };
                lineDetail.BillableStatus = BillableStatusEnum.NotBillable;
                lineDetail.BillableStatusSpecified = true;
                line.AnyIntuitObject = lineDetail;
                lines.Add(line);
                //}

                #endregion

                #region Discount

                //if (syncOrder.Discount != 0)
                //{
                //    string discountFeeAccountId = accounts.Find(i => string.Equals(i.Name, Discount))?.Id;
                //    if (string.IsNullOrEmpty(discountFeeAccountId))
                //    {
                //        discountFeeAccountId = InsertAccount(context, AccountTypeEnum.Expense, Discount, AccountClassificationEnum.Expense, BankChargesSubType);
                //    }

                //    Line line = new Line();
                //    line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
                //    line.DetailTypeSpecified = true;
                //    line.Amount = syncOrder.Discount;
                //    line.AmountSpecified = true;
                //    line.Description = Discount;

                //    AccountBasedExpenseLineDetail lineDetail = new AccountBasedExpenseLineDetail();
                //    lineDetail.AccountRef = new ReferenceType { Value = discountFeeAccountId };
                //    lineDetail.BillableStatus = BillableStatusEnum.NotBillable;
                //    lineDetail.BillableStatusSpecified = true;
                //    line.AnyIntuitObject = lineDetail;
                //    lines.Add(line);
                //}

                #endregion

                #region Shipping

                //if (syncOrder.Shipping > 0)
                //{
                //    string shippingFeeAccountId = accounts.Find(i => string.Equals(i.Name, Shipping))?.Id;
                //    if (string.IsNullOrEmpty(shippingFeeAccountId))
                //    {
                //        shippingFeeAccountId = InsertAccount(context, AccountTypeEnum.Expense, Shipping, AccountClassificationEnum.Expense, BankChargesSubType);
                //    }

                //    Line line = new Line();
                //    line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
                //    line.DetailTypeSpecified = true;
                //    line.Amount = syncOrder.Shipping;
                //    line.AmountSpecified = true;
                //    line.Description = Shipping;

                //    AccountBasedExpenseLineDetail lineDetail = new AccountBasedExpenseLineDetail();
                //    lineDetail.AccountRef = new ReferenceType { Value = shippingFeeAccountId };
                //    lineDetail.BillableStatus = BillableStatusEnum.NotBillable;
                //    lineDetail.BillableStatusSpecified = true;
                //    line.AnyIntuitObject = lineDetail;
                //    lines.Add(line);
                //}

                #endregion

                #region NetworkFee

                //if (syncOrder.NetworkFee > 0)
                //{
                //    string transferFeeAccountId = accounts.Find(i => string.Equals(i.Name, TransferFee))?.Id;
                //    if (string.IsNullOrEmpty(transferFeeAccountId))
                //    {
                //        transferFeeAccountId = InsertAccount(context, AccountTypeEnum.Expense, TransferFee, AccountClassificationEnum.Expense, BankChargesSubType);
                //    }

                //    Line line = new Line();
                //    line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
                //    line.DetailTypeSpecified = true;
                //    line.Amount = syncOrder.NetworkFee;
                //    line.AmountSpecified = true;
                //    line.Description = TransferFee;

                //    AccountBasedExpenseLineDetail lineDetail = new AccountBasedExpenseLineDetail();
                //    lineDetail.AccountRef = new ReferenceType { Value = transferFeeAccountId };
                //    lineDetail.BillableStatus = BillableStatusEnum.NotBillable;
                //    lineDetail.BillableStatusSpecified = true;
                //    line.AnyIntuitObject = lineDetail;
                //    lines.Add(line);
                //}

                #endregion

                #region Tax

                //if (syncOrder.Tax > 0)
                //{
                //    string taxAccountId = accounts.Find(i => string.Equals(i.Name, Tax))?.Id;
                //    if (string.IsNullOrEmpty(taxAccountId))
                //    {
                //        taxAccountId = InsertAccount(context, AccountTypeEnum.Expense, Tax, AccountClassificationEnum.Expense, BankChargesSubType);
                //    }

                //    Line line = new Line();
                //    line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
                //    line.DetailTypeSpecified = true;
                //    line.Amount = syncOrder.Tax;
                //    line.AmountSpecified = true;
                //    line.Description = Tax;

                //    AccountBasedExpenseLineDetail lineDetail = new AccountBasedExpenseLineDetail();
                //    lineDetail.AccountRef = new ReferenceType { Value = taxAccountId };
                //    lineDetail.BillableStatus = BillableStatusEnum.NotBillable;
                //    lineDetail.BillableStatusSpecified = true;
                //    line.AnyIntuitObject = lineDetail;
                //    lines.Add(line);
                //}

                #endregion

                #region ExchangeFee

                //if (syncOrder.ExchangeFee > 0)
                //{
                //    //formula - SubTotal() + Tax + Shipping - Discount

                //    string exchangeFeeAccountId = accounts.Find(i => string.Equals(i.Name, ExchangeFee))?.Id;
                //    if (string.IsNullOrEmpty(exchangeFeeAccountId))
                //    {
                //        exchangeFeeAccountId = InsertAccount(context, AccountTypeEnum.Expense, ExchangeFee, AccountClassificationEnum.Expense, BankChargesSubType);
                //    }

                //    Line line = new Line();
                //    line.DetailType = LineDetailTypeEnum.AccountBasedExpenseLineDetail;
                //    line.DetailTypeSpecified = true;
                //    line.Amount = (syncOrder.OrderItems.Sum(i => i.Amount) + syncOrder.Tax - syncOrder.Discount) / 100 * syncOrder.ExchangeFee;
                //    line.AmountSpecified = true;
                //    line.Description = ExchangeFee;

                //    AccountBasedExpenseLineDetail lineDetail = new AccountBasedExpenseLineDetail();
                //    lineDetail.AccountRef = new ReferenceType { Value = exchangeFeeAccountId };
                //    lineDetail.BillableStatus = BillableStatusEnum.NotBillable;
                //    lineDetail.BillableStatusSpecified = true;
                //    line.AnyIntuitObject = lineDetail;
                //    lines.Add(line);
                //}

                #endregion

                DataService qbService = new DataService(context);
                Intuit.Ipp.Data.Purchase entity = new Intuit.Ipp.Data.Purchase
                {
                    AccountRef = new ReferenceType { Value = accountId },
                    Line = lines.ToArray(),
                    EntityRef = new ReferenceType { Value = vendorId },
                    PaymentTypeSpecified = true,
                    PaymentType = PaymentTypeEnum.Cash,
                    PaymentMethodRef = new ReferenceType { Value = paymentMethodId },
                    Credit = false,
                    CreditSpecified = true,
                    PrintStatus = PrintStatusEnum.NotSet,
                    PrintStatusSpecified = true,
                    TxnDate = syncOrder.OrderDate ?? DateTime.Today,
                    //PrivateNote = DestinationProfileDesc,                    
                    sparseSpecified = true
                };

                var id = qbService.Add(entity);

                return id.Id;
            }
            catch (Intuit.Ipp.Exception.ValidationException ex)
            {
                throw new Exception(ex.Message, ex);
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


        #endregion

        #region Payements


        #region Get

        public List<QbPaymentMethod> GetPaymentMethodsList(ServiceContext context, string name = "")
        {
            var methodsList = new List<QbPaymentMethod>();

            var cmd = "SELECT * FROM PaymentMethod";

            if (!string.IsNullOrEmpty(name))
                cmd += $" WHERE Name = '{name.PrepareForSql()}'";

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

                var accounts = GetCategoriesList(context, name: Coins);
                string accountId = accounts.Find(i => string.Equals(i.Name, Coins))?.Id;
                if (string.IsNullOrEmpty(accountId))
                {
                    accountId = InsertAccount(context, AccountTypeEnum.Bank, Coins, AccountClassificationEnum.Asset, CashOnHandSubType);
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
            catch (Intuit.Ipp.Exception.ValidationException ex)
            {
                throw new Exception(ex.Message, ex);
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
            try
            {
                DataService qbService = new DataService(context);
                Intuit.Ipp.Data.PaymentMethod entity = new Intuit.Ipp.Data.PaymentMethod()
                {
                    Name = name.PrepareForSql(),
                    Active = true,
                    ActiveSpecified = true,
                };
                var id = qbService.Add(entity);
                return id.Id;
            }
            catch (Intuit.Ipp.Exception.ValidationException ex)
            {
                throw new Exception(ex.Message, ex);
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


        #endregion

        #region Attachment

        public string UploadAttachment(ServiceContext context, QbMain.eReferenceType referenceType, string referenceId, string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    DataService qbService = new DataService(context);
                    Intuit.Ipp.Data.Attachable attachment = new Intuit.Ipp.Data.Attachable
                    {
                        AttachableRef = new AttachableRef[]
                        {
                            new AttachableRef
                            {
                                EntityRef = new ReferenceType() {type = referenceType.ToString(), Value = referenceId}
                            }
                        }
                    };

                    FileInfo file = new System.IO.FileInfo(filePath);
                    using (System.IO.FileStream fs = file.OpenRead())
                    {
                        attachment.ContentType = "application/pdf";
                        attachment.FileName = file.Name;
                        Attachable attachableUploaded = qbService.Upload(attachment, fs);
                        return attachableUploaded?.Id ?? null;
                    }
                }
            }
            catch (Intuit.Ipp.Exception.ValidationException ex)
            {
                throw new Exception(ex.Message, ex);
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

            return null;
        }

        public string GetAttachmentUrl(ServiceContext context, string attachmentId)
        {
            try
            {
                QueryService<Attachable> entityQuery = new QueryService<Attachable>(context);
                List<Attachable> attachable = entityQuery.ExecuteIdsQuery("SELECT * FROM Attachable where Id='" + attachmentId + "'").ToList<Attachable>();
                return attachable.First().TempDownloadUri;
            }
            catch (Intuit.Ipp.Exception.ValidationException ex)
            {
                throw new Exception(ex.Message, ex);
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

        public void TestMethod(ServiceContext context, string filePath)
        {
            try
            {
                //var id = CreateVendor(context, asd);
            }
            catch (Intuit.Ipp.Exception.ValidationException ex)
            {
                throw new Exception(ex.Message, ex);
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

    }
}
