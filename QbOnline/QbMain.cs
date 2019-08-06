#region using

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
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

        public QBOnlineClient InitilizeQbClient(string token, string companyId)
        {
            ClientConfiguration сlientConfiguration = QbHelper.GetClientConfig(companyId);

            var qbOnlineClient = new QBOnlineClient(new RequestFactory(), сlientConfiguration);
            qbOnlineClient.GetCurrentToken(token);
            return qbOnlineClient;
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

        public string InsertSalesReceipt(QBOnlineClient qbOnlineClient, DataItems.SyncOrder syncOrder)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.InsertSalesReceipt(context, syncOrder);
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
            AccountClassificationEnum c = (AccountClassificationEnum) classification;

            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(qbOnlineClient);
            return provider.InsertAccount(context, t, name, c, accountSubType);
        }

        #endregion

        #region Auth Methods

        public string GetTokenWithCode(string companyId, string code)
        {
            var provider = new QbHelper();
            return provider.GetTokenWithCode(companyId, code);
        }

        public string GetCurrentToken(string token, string companyId)
        {
            var provider = new QbHelper();
            return provider.GetCurrentToken(token, companyId);
        }

        #endregion

        #region Help Methods

        public string GetLoginLinkUri(string companyId, string redirectUrlSuffix)
        {
            QBOnlineClient client = new QBOnlineClient(new RequestFactory(), QbHelper.GetClientConfig(companyId));
            return client.GetLoginLinkUri(null, redirectUrlSuffix);
        }

        public List<SyncOrder> ConvertDsToSyncOrders(System.Data.DataSet ds)
        {
            return SyncOrder.ConvertDtToSyncOrders(ds);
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
        #endregion
    }
}
