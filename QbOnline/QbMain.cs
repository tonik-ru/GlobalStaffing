#region using

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Intuit.Ipp.Data;
using QbOnline.Client.Impl;
using QbOnline.Client.Infrastructure;
using QbOnline.DataItems;
using QbOnline.DataItems.QBO;

#endregion

namespace QbOnline
{
    public class QbMain
    {
        private const string Token = "Q011569605419GWZDGtNbWwqNtu0jCY7AXc4jDSavIk118Fs4h";
        private const string CompanyId = "193514662293019";

        static void Main(string[] args)
        {
            QbMain qbOnline = new QbMain();
            var loginUri = qbOnline.GetLoginLinkUri(CompanyId);
            var token = qbOnline.GetTokenWithCode(CompanyId, "Q011560892477yc8ykItOoTXq0FSIKVz6SeJavbTqzHAvEKlQy");
            var vendors = qbOnline.GetVendors(Token, CompanyId);

            var categories = qbOnline.GetCategoriesList(Token, CompanyId);
        }

        #region Sync Methods

        public List<QbVendor> GetVendors(string token, string companyId)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(token, companyId);
            return provider.GetVendors(context);
        }

        public List<QbAccount> GetCategoriesList(string token, string companyId)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(token, companyId);
            return provider.GetCategoriesList(context);
        }

        public List<QbPaymentMethod> GetPaymentMethodsList(string token, string companyId)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(token, companyId);
            return provider.GetPaymentMethodsList(context);
        }

        public string InsertNetOrderToQb(string token, string companyId, DataItems.SyncOrder syncOrder)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(token, companyId);
            return provider.InsertPurchaseOrder(context, syncOrder);
        }

        public string InsertPaymentToQb(string token, string companyId, DataItems.SyncOrder syncOrder)
        {
            var provider = new QbHelper();
            var context = provider.InitializeQBOServiceContextUsingOAuth(token, companyId);
            return provider.InsertPayment(context, syncOrder);
        }

        #endregion


        #region Auth Methods

        public string GetTokenWithCode(string companyId, string code)
        {
            var provider = new QbHelper();
            return provider.GetTokenWithCode(companyId, code);
        }

        public string UpdateToken(string token, string companyId)
        {
            var provider = new QbHelper();
            return provider.UpdateToken(token, companyId);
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
