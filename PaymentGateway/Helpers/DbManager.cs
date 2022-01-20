#region using

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Common.Services;

#endregion

namespace PaymentGateway.Helpers
{
    internal class DbManager
    {
        public static SqlConnection CN => new SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings["db"].ConnectionString);

        public static DataTable SaveMerchantOrder(int id, int customerId, string orderId = null, double? amount = null, int? clientId = null,
            string email = null, string firstName = null, string lastName = null, string address1 = null, string address2 = null, string city = null,
            string state = null, string postalCode = null, string countryCode = null, string phone = null, int? ccId = null, string ccBin = null,
            string ccBrand = null, string ccType = null, string ccCategory = null, string ccCountryCode = null, string ccCurrencyCode = null,
            string ccIssuer = null, string ccIssuerWebsite = null, string ccIssuerPhone = null, bool? ccCommercial = null, bool? ccPrepaid = null,
            string ccLast4 = null, DateTime? ccExpDt = null, string cc = null, int? confirmStatus = null, string confirmReason = null,
            DateTime? confirmDate = null)
        {
            var sqlParams = new List<SqlParameter>();
            sqlParams.Add(new SqlParameter("@id", id));
            sqlParams.Add(new SqlParameter("@customerID", customerId));

            if (!string.IsNullOrEmpty(orderId)) sqlParams.Add(new SqlParameter("@orderID", orderId));
            if (amount != null) sqlParams.Add(new SqlParameter("@amount", amount));
            if (confirmStatus != null) sqlParams.Add(new SqlParameter("@confirmStatus", confirmStatus));
            if (!string.IsNullOrEmpty(confirmReason)) sqlParams.Add(new SqlParameter("@confirmReason", confirmReason));
            if (confirmDate != null) sqlParams.Add(new SqlParameter("@confirmDate", confirmDate));

            if (clientId != null) sqlParams.Add(new SqlParameter("@clientId", clientId));
            if (!string.IsNullOrEmpty(email)) sqlParams.Add(new SqlParameter("@email", email));
            if (!string.IsNullOrEmpty(firstName)) sqlParams.Add(new SqlParameter("@firstName", firstName));
            if (!string.IsNullOrEmpty(lastName)) sqlParams.Add(new SqlParameter("@lastName", lastName));
            if (!string.IsNullOrEmpty(address1)) sqlParams.Add(new SqlParameter("@address1", address1));
            if (!string.IsNullOrEmpty(address2)) sqlParams.Add(new SqlParameter("@address2", address2));
            if (!string.IsNullOrEmpty(city)) sqlParams.Add(new SqlParameter("@city", city));
            if (!string.IsNullOrEmpty(state)) sqlParams.Add(new SqlParameter("@state", state));
            if (!string.IsNullOrEmpty(postalCode)) sqlParams.Add(new SqlParameter("@postalCode", postalCode));
            if (!string.IsNullOrEmpty(countryCode)) sqlParams.Add(new SqlParameter("@countryCode", countryCode));
            if (!string.IsNullOrEmpty(phone)) sqlParams.Add(new SqlParameter("@phone", phone));

            if (ccId != null) sqlParams.Add(new SqlParameter("@ccID", ccId));
            if (!string.IsNullOrEmpty(ccBin)) sqlParams.Add(new SqlParameter("@ccBin", ccBin));
            if (!string.IsNullOrEmpty(ccBrand)) sqlParams.Add(new SqlParameter("@ccBrand", ccBrand));
            if (!string.IsNullOrEmpty(ccType)) sqlParams.Add(new SqlParameter("@ccType", ccType));
            if (!string.IsNullOrEmpty(ccCategory)) sqlParams.Add(new SqlParameter("@ccCategory", ccCategory));
            if (!string.IsNullOrEmpty(ccCountryCode)) sqlParams.Add(new SqlParameter("@ccCountryCode", ccCountryCode));
            if (!string.IsNullOrEmpty(ccCurrencyCode)) sqlParams.Add(new SqlParameter("@ccCurrencyCode", ccCurrencyCode));
            if (!string.IsNullOrEmpty(ccIssuer)) sqlParams.Add(new SqlParameter("@ccIssuer", ccIssuer));
            if (!string.IsNullOrEmpty(ccIssuerWebsite)) sqlParams.Add(new SqlParameter("@ccIssuerWebsite", ccIssuerWebsite));
            if (!string.IsNullOrEmpty(ccIssuerPhone)) sqlParams.Add(new SqlParameter("@ccIssuerPhone", ccIssuerPhone));
            if (ccCommercial != null) sqlParams.Add(new SqlParameter("@ccCommercial", ccCommercial));
            if (ccPrepaid != null) sqlParams.Add(new SqlParameter("@ccPrepaid", ccPrepaid));
            if (!string.IsNullOrEmpty(ccLast4)) sqlParams.Add(new SqlParameter("@ccLast4", ccLast4));
            if (ccExpDt != null) sqlParams.Add(new SqlParameter("@ccExpDt", ccExpDt));
            if (!string.IsNullOrEmpty(cc)) sqlParams.Add(new SqlParameter("@cc", cc));

            return DB.ExecuteDT(CN, "spSaveMerchantOrder", sqlParams.ToArray());
        }

        public static DataTable SaveMerchantTransaction(int id, int customerId, int typeId, int orderId, int? refundParentId = null,
            int? replenishParentID = null, int? feeParentId = null, int? withdrawParentId = null, string holdTransferId = null,
            double? amount = null, string transferId = null, string status = null, DateTime? dueDate = null)
        {
            var sqlParams = new List<SqlParameter>();
            sqlParams.Add(new SqlParameter("@id", id));
            sqlParams.Add(new SqlParameter("@customerID", customerId));
            sqlParams.Add(new SqlParameter("@typeID", typeId));
            sqlParams.Add(new SqlParameter("@orderID", orderId));

            if (refundParentId != null) sqlParams.Add(new SqlParameter("@refundParentID", refundParentId));
            if (replenishParentID != null) sqlParams.Add(new SqlParameter("@replenishParentID", replenishParentID));
            if (feeParentId != null) sqlParams.Add(new SqlParameter("@feeParentID", feeParentId));
            if (withdrawParentId != null) sqlParams.Add(new SqlParameter("@withdrawParentID", withdrawParentId));

            if (amount != null) sqlParams.Add(new SqlParameter("@amount", amount));
            if (!string.IsNullOrEmpty(transferId)) sqlParams.Add(new SqlParameter("@transferID", transferId));
            if (!string.IsNullOrEmpty(status)) sqlParams.Add(new SqlParameter("@status", status));
            if (dueDate != null) sqlParams.Add(new SqlParameter("@dueDate", dueDate));

            return DB.ExecuteDT(CN, "spSaveMerchantTransaction", sqlParams.ToArray());
        }

        public static DataTable GetMerchantCC(int customerId, string firstName, string lastName, string postalCode, string countryCode, string bin, string ccLast4)
        {
            var sqlParams = new List<SqlParameter>();
            sqlParams.Add(new SqlParameter("@customerID", customerId));
            sqlParams.Add(new SqlParameter("@firstName", firstName));
            sqlParams.Add(new SqlParameter("@lastName", lastName));
            sqlParams.Add(new SqlParameter("@postalCode", postalCode));
            sqlParams.Add(new SqlParameter("@countryCode", countryCode));
            sqlParams.Add(new SqlParameter("@bin", bin));
            sqlParams.Add(new SqlParameter("@ccLast4", ccLast4));

            return DB.ExecuteDT(CN, "spGetMerchantCC", sqlParams.ToArray());
        }

        public static DataTable GetClientCCOrder(int id)
        {
            var sqlParams = new List<SqlParameter>();
            sqlParams.Add(new SqlParameter("@id", id));

            return DB.ExecuteDT(CN, "spGetClientCCOrder", sqlParams.ToArray());
        }

        public static DataTable GetMerchantData(int customerId, int clientID, int ccId)
        {
            var sqlParams = new List<SqlParameter>();
            sqlParams.Add(new SqlParameter("@customerID", customerId));
            sqlParams.Add(new SqlParameter("@clientID", clientID));
            sqlParams.Add(new SqlParameter("@ccId", ccId));

            return DB.ExecuteDT(CN, "spGetMerchantData", sqlParams.ToArray());
        }

        public static DataTable SaveMerchantData(int customerId, int? clientId = null, string email = null, string firstName = null,
            string lastName = null, string address1 = null, string address2 = null, string city = null, string state = null,
            string postalCode = null, string countryCode = null, string phone = null, int? ccId = null, string ccBin = null,
            string ccBrand = null, string ccType = null, string ccCategory = null, string ccCountryCode = null,
            string ccCurrencyCode = null, string ccIssuer = null, string ccIssuerWebsite = null, string ccIssuerPhone = null,
            bool? ccCommercial = null, bool? ccPrepaid = null, string ccLast4 = null, DateTime? ccExpDt = null, string cc = null)
        {
            var sqlParams = new List<SqlParameter>();
            sqlParams.Add(new SqlParameter("@customerID", customerId));

            if (clientId != null) sqlParams.Add(new SqlParameter("@clientId", clientId));
            if (!string.IsNullOrEmpty(email)) sqlParams.Add(new SqlParameter("@email", email));
            if (!string.IsNullOrEmpty(firstName)) sqlParams.Add(new SqlParameter("@firstName", firstName));
            if (!string.IsNullOrEmpty(lastName)) sqlParams.Add(new SqlParameter("@lastName", lastName));
            if (!string.IsNullOrEmpty(address1)) sqlParams.Add(new SqlParameter("@address1", address1));
            if (!string.IsNullOrEmpty(address2)) sqlParams.Add(new SqlParameter("@address2", address2));
            if (!string.IsNullOrEmpty(city)) sqlParams.Add(new SqlParameter("@city", city));
            if (!string.IsNullOrEmpty(state)) sqlParams.Add(new SqlParameter("@state", state));
            if (!string.IsNullOrEmpty(postalCode)) sqlParams.Add(new SqlParameter("@postalCode", postalCode));
            if (!string.IsNullOrEmpty(countryCode)) sqlParams.Add(new SqlParameter("@countryCode", countryCode));
            if (!string.IsNullOrEmpty(phone)) sqlParams.Add(new SqlParameter("@phone", phone));

            if (ccId != null) sqlParams.Add(new SqlParameter("@ccID", ccId));
            if (!string.IsNullOrEmpty(ccBin)) sqlParams.Add(new SqlParameter("@ccBin", ccBin));
            if (!string.IsNullOrEmpty(ccBrand)) sqlParams.Add(new SqlParameter("@ccBrand", ccBrand));
            if (!string.IsNullOrEmpty(ccType)) sqlParams.Add(new SqlParameter("@ccType", ccType));
            if (!string.IsNullOrEmpty(ccCategory)) sqlParams.Add(new SqlParameter("@ccCategory", ccCategory));
            if (!string.IsNullOrEmpty(ccCountryCode)) sqlParams.Add(new SqlParameter("@ccCountryCode", ccCountryCode));
            if (!string.IsNullOrEmpty(ccCurrencyCode)) sqlParams.Add(new SqlParameter("@ccCurrencyCode", ccCurrencyCode));
            if (!string.IsNullOrEmpty(ccIssuer)) sqlParams.Add(new SqlParameter("@ccIssuer", ccIssuer));
            if (!string.IsNullOrEmpty(ccIssuerWebsite)) sqlParams.Add(new SqlParameter("@ccIssuerWebsite", ccIssuerWebsite));
            if (!string.IsNullOrEmpty(ccIssuerPhone)) sqlParams.Add(new SqlParameter("@ccIssuerPhone", ccIssuerPhone));
            if (ccCommercial != null) sqlParams.Add(new SqlParameter("@ccCommercial", ccCommercial));
            if (ccPrepaid != null) sqlParams.Add(new SqlParameter("@ccPrepaid", ccPrepaid));
            if (!string.IsNullOrEmpty(ccLast4)) sqlParams.Add(new SqlParameter("@ccLast4", ccLast4));
            if (ccExpDt != null) sqlParams.Add(new SqlParameter("@ccExpDt", ccExpDt));
            if (!string.IsNullOrEmpty(cc)) sqlParams.Add(new SqlParameter("@cc", cc));

            return DB.ExecuteDT(CN, "SpSaveMerchantData", sqlParams.ToArray());
        }

        public static DataTable GetAddresses(int customerId)
        {
            var sqlParams = new List<SqlParameter>();
            sqlParams.Add(new SqlParameter("@customerID", customerId));

            return DB.ExecuteDT(CN, "spGetAddresses", sqlParams.ToArray());
        }

        public static DataTable SaveAddress(int id, int customerId, int type, string name = null, string phone = null, string emailAddress = null, string address1 = null, string address2 = null,
            string country = null, string city = null, string state = null, string zip = null)
        {
            var sqlParams = new List<SqlParameter>();
            sqlParams.Add(new SqlParameter("@id", id));
            sqlParams.Add(new SqlParameter("@customerID", customerId));
            sqlParams.Add(new SqlParameter("@type", type));

            if (name != null) sqlParams.Add(new SqlParameter("@name", name));
            if (phone != null) sqlParams.Add(new SqlParameter("@phone", phone));
            if (emailAddress != null) sqlParams.Add(new SqlParameter("@emailAddress", emailAddress));
            if (address1 != null) sqlParams.Add(new SqlParameter("@address1", address1));
            if (address2 != null) sqlParams.Add(new SqlParameter("@address2", address2));
            if (country != null) sqlParams.Add(new SqlParameter("@country", country));
            if (city != null) sqlParams.Add(new SqlParameter("@city", city));
            if (state != null) sqlParams.Add(new SqlParameter("@state", state));
            if (zip != null) sqlParams.Add(new SqlParameter("@zip", zip));
            
            return DB.ExecuteDT(CN, "spSaveAddress", sqlParams.ToArray());
        }

        public static int GetCustomerPrimaryAccount(int customerId)
        {
            var sqlParams = new List<SqlParameter>();
            sqlParams.Add(new SqlParameter("@customerID", customerId));

            return DB.ExecuteDT(CN, "spGetCustomerPrimaryAccount", sqlParams.ToArray()).Rows[0].Field<int>("id");
        }
    }
}