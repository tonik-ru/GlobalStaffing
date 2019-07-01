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

        public QBOnlineClient InitilizeQbClient(string token, string companyId) {
            ClientConfiguration сlientConfiguration = QbHelper.GetClientConfig(companyId);

            var QbOnlineClient = new QBOnlineClient(new RequestFactory(), сlientConfiguration);
            QbOnlineClient.GetCurrentToken(token);
            return QbOnlineClient;
        }

        public List<QbVendor> GetVendors(QBOnlineClient QbOnlineClient)
        {
            var provider = new QbHelper();
            var context //= provider.InitializeQBOServiceContextUsingOAuth(token, companyId, out token);
            return provider.GetVendors(context);
        }

        public List<QbAccount> GetCategoriesList(string token, string companyId)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(token, companyId, out token);
            return provider.GetCategoriesList(context);
        }

        public List<QbPaymentMethod> GetPaymentMethodsList(string token, string companyId)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(token, companyId, out token);
            return provider.GetPaymentMethodsList(context);
        }

        public string InsertPurchaseOrder(string token, string companyId, DataItems.SyncOrder syncOrder, out string currentToken)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(token, companyId, out token);
            currentToken = token;
            return provider.InsertPurchaseOrder(context, syncOrder);
        }

        public string InsertSalesReceipt(string token, string companyId, DataItems.SyncOrder syncOrder, out string currentToken)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(token, companyId, out token);
            currentToken = token;
            return provider.InsertSalesReceipt(context, syncOrder);
        }

        public string InsertPayment(string token, string companyId, DataItems.SyncOrder syncOrder, out string currentToken)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(token, companyId, out token);
            currentToken = token;
            return provider.InsertPayment(context, syncOrder);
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

        public string GetLoginLinkUri(string companyId)
        {
            QBOnlineClient client = new QBOnlineClient(new RequestFactory(), QbHelper.GetClientConfig(companyId));
            return client.GetLoginLinkUri();
        }

        public List<SyncOrder> ConvertDsToSyncOrders(System.Data.DataSet ds)
        {
            return SyncOrder.ConvertDtToSyncOrders(ds);
        }

        #endregion

    }
}
