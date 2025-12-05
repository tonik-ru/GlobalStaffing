using SCE.ViaBtc.Common.Models;
using System.Collections.Generic;
using System.ServiceModel;
using System.ServiceModel.Web;

namespace SCE.ViaBtc.Common.Interfaces
{
    [ServiceContract]
    interface IViaBtcContractService
    {
        [OperationContract]
        SubAccountResponse CreateSubAccount(SubAccountRequest request);

        [OperationContract]
        [WebInvoke(Method = "POST", BodyStyle = WebMessageBodyStyle.WrappedRequest, UriTemplate = "UpdateToken")]
        string UpdateToken(UpdateTokenRequest request);

        [OperationContract]
        [WebInvoke(Method = "POST", BodyStyle = WebMessageBodyStyle.WrappedRequest, UriTemplate = "GetAccountBalance")]
        string GetAccountBalance(GetAccountBalanceRequest request);

        [OperationContract]
        [WebInvoke(Method = "POST", BodyStyle = WebMessageBodyStyle.WrappedRequest, UriTemplate = "UpdateMinimalPayment")]
        string UpdateMinimalPayment(UpdateMinimalPaymentRequest request);

        [OperationContract]
        [WebInvoke(Method = "POST", BodyStyle = WebMessageBodyStyle.WrappedRequest, UriTemplate = "UpdateWithdrawAddress")]
        string UpdateWithdrawAddress(UpdateWithdrawAddressRequest request);

        [OperationContract]
        [WebInvoke(Method = "POST", BodyStyle = WebMessageBodyStyle.WrappedRequest)]
        AccountBalanceResponse GetAccountBalanceV2(GetAccountBalanceRequest request);
    }

    public enum PoolType
    {
        ViaBtc = 0,
        Antpool = 1,
        F2Pool = 2,
        Emcd = 3,
        Miningcore = 4
    }

    public class BaseRequest
    {
        public string ApiKey { get; set; }
        public PoolType PoolType { get; set; }
        public eNFTHarvestDataType HarvestPoolType { get; set; }
    }

    public class UpdateTokenRequest : BaseRequest
    {
        public string Token { get; set; }
        public int RefreshIntervalMinutes { get; set; }
    }

    public class GetAccountBalanceRequest : BaseRequest
    {
        public int SubAccountId { get; set; }
        public string CoinCode { get; set; }
        public string UserId { get; set; }
    }

    public class UpdateMinimalPaymentRequest : BaseRequest
    {
        public int SubAccountId { get; set; }
        public string MinimalPaymentAmount { get; set; }
        public string UserId { get; set; }
        public string Coin { get; set; }
    }

    public class UpdateWithdrawAddressRequest : BaseRequest
    {
        public int NftId { get; set; }
        public List<WithdrawAddress> WithdrawAddresses { get; set; }
    }

    public class SubAccountRequest : BaseRequest
    {
        public string SubAccountName { get; set; }
        public string Wallet { get; set; }
        public string MinimalPaymentAmount { get; set; }
        public int SubAccountId { get; set; }
        public int NftId { get; set; }
        public string SubAccountDescription { get; set; }
        public List<WithdrawAddress> WithdrawAddresses { get; set; }
        public string MiningCoinCode { get; set; }
    }

    public class WithdrawAddress
    {
        public string Coin { get; set; }
        public string Address { get; set; }
        public string MinimalPaymentAmount { get; set; }
        public string Message { get; set; }
    }

    public class SubAccountResponse
    {
        public int SubAccountId { get; set; }
        public string WatcherLink { get; set; }
        public string Message { get; set; }
        public string Error { get; set; }
        public string UserId { get; set; }
        public string ApiKey { get; set; }
        public string ApiSecret { get; set; }
    }

    public class AccountBalanceResponse
    {
        public List<AccountBalance> Balances { get; set; }
    }

    public class AccountBalance
    {
        public string Coin { get; set; }
        public decimal Balance { get; set; }
    }
}
