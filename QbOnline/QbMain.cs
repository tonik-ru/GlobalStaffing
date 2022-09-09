#region using

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Intuit.Ipp.Data;
using QbOnline.Client.Configuration;
using QbOnline.Client.Impl;
using QbOnline.Client.Infrastructure;
using QbOnline.DataItems;
using QbOnline.DataItems.QBO;

#endregion

namespace QbOnline
{
    public class QbMain
    {

        #region Sync Methods

        public QBOnlineClient InitilizeQbClient(string token, string companyId, string proxyString = "")
        {
            ClientConfiguration сlientConfiguration = QbHelper.GetClientConfig(companyId);
            var qbOnlineClient = new QBOnlineClient(new RequestFactory(), сlientConfiguration , proxyString);
            qbOnlineClient.GetCurrentToken(token);

            return qbOnlineClient;
        }

        public static IWebProxy InitializeProxy(string proxyString)
        {
            string host = string.Empty, port = string.Empty, password = string.Empty, login = string.Empty;

            if (!string.IsNullOrEmpty(proxyString))
            {
                var proxySplittedStr = proxyString.Split(':');

                host = proxySplittedStr.Length > 1 ? proxySplittedStr[0] : string.Empty;
                port = proxySplittedStr.Length > 1 ? proxySplittedStr[1] : string.Empty;
                login = proxySplittedStr.Length > 3 ? proxySplittedStr[2] : string.Empty;
                password = proxySplittedStr.Length > 3 ? proxySplittedStr[3] : string.Empty;

            }
            IWebProxy iProxy;

            if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(port))
                return null;
            else
                iProxy = new WebProxy($"{host}:{port}");

            if (!string.IsNullOrEmpty(login) && !string.IsNullOrEmpty(password))
                iProxy.Credentials = new NetworkCredential(login, password);

            return iProxy;
        }

        public List<QbVendor> GetVendors(QBOnlineClient qbOnlineClient)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.GetVendors(context);
        }

        public List<QbAccount> GetCategoriesList(QBOnlineClient qbOnlineClient)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.GetCategoriesList(context);
        }

        public List<QbPaymentMethod> GetPaymentMethodsList(QBOnlineClient qbOnlineClient)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(null);
            return provider.GetPaymentMethodsList(context);
        }

        public string InsertPurchaseOrder(QBOnlineClient qbOnlineClient, DataItems.SyncOrder syncOrder)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.InsertPurchaseOrder(context, syncOrder);
        }

        public string InsertPurchaseOrderDestinationProfile(QBOnlineClient qbOnlineClient, DataItems.SyncOrder syncOrder)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.InsertPurchaseOrderDestinationProfile(context, syncOrder);
        }

        public string InsertSalesReceipt(QBOnlineClient qbOnlineClient, DataItems.SyncOrder syncOrder)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.InsertSalesReceipt(context, syncOrder);
        }

        public string InsertSalesReceiptDestinationProfile(QBOnlineClient qbOnlineClient, DataItems.SyncOrder syncOrder)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.InsertSalesReceiptDestinationProfile(context, syncOrder);
        }

        public List<Invoice> GetInvoices(QBOnlineClient qbOnlineClient, string docNumber, DateTime startDate, DateTime endDate)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.GetInvoices(context, docNumber, startDate, endDate);
        }

        public List<Customer> GetCustomers(QBOnlineClient qbOnlineClient, int customerId = 0, string name = "")
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.GetCustomers(context, customerId, name);
        }

        public void UpdateInvoiceNote(QBOnlineClient qbOnlineClient, string docNumber, string customerMemo, string privateNote)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            provider.UpdateInvoiceNote(context, docNumber, customerMemo, privateNote);
        }
        
        public string InsertPayment(QBOnlineClient qbOnlineClient, DataItems.SyncOrder syncOrder)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.InsertPayment(context, syncOrder);
        }

        public string CreateVendor(QBOnlineClient qbOnlineClient, string name, string companyName = "", string phone = "", string country = "", string city = "",
           string state = "", string zip = "", string address1 = "", string address2 = "")
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.CreateVendor(context, name, companyName, phone, country, city, state, zip, address1, address2);
        }

        public string CreateCategory(QBOnlineClient qbOnlineClient, eAccountType accountType,
             string name, eAccountClassification classification = eAccountClassification.Revenue, string accountSubType = "")
        {

            AccountTypeEnum t = (AccountTypeEnum)accountType;
            AccountClassificationEnum c = (AccountClassificationEnum)classification;

            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.InsertAccount(context, t, name, c, accountSubType);
        }

        public string UploadAttachment(QBOnlineClient qbOnlineClient, eReferenceType referenceType, string referenceId, string filePath)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.UploadAttachment(context, referenceType, referenceId, filePath);
        }

        public string GetAttachmentUrl(QBOnlineClient qbOnlineClient, string attachmentId)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.GetAttachmentUrl(context,attachmentId);
        }

        #endregion

        #region Auth Methods

        public string GetTokenWithCode(string companyId, string code, string proxySting = "")
        {
            var provider = new QbHelper();
            return provider.GetTokenWithCode(companyId, code, proxySting);
        }

        #endregion

        #region Help Methods

        public string GetLoginLinkUri(string companyId, string redirectUrlSuffix)
        {
            QBOnlineClient client = new QBOnlineClient(new RequestFactory(), QbHelper.GetClientConfig(companyId));
            return client.GetLoginLinkUri(null, redirectUrlSuffix);
        }

        public List<SyncOrder> ConvertDsToSyncOrders(System.Data.DataSet ds, int CustomerID )
        {
            return SyncOrder.ConvertDtToSyncOrders(ds, CustomerID);
        }

        public void TestMethod(QBOnlineClient qbOnlineClient, string filePath = "")
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            provider.TestMethod(context, filePath);
        }

        #endregion

        #region enums 

        public enum eAccountType
        {
            Income = 10,
            Expense = 12,
        }

        public enum eAccountClassification
        {
            Expense = 2,
            Revenue = 4
        }

        public enum eReferenceType
        {
            SalesReceipt,
            Purchase
        }

        #endregion
    }
}
