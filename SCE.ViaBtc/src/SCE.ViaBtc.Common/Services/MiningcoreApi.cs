using MiningcoreClient;
using SCE.ViaBtc.Common.Interfaces;
using SCE.ViaBtc.Common.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Services
{
    public class MiningcoreApi : BaseApi, IViaBtcContractService
    {
        public MiningcoreApi() : base("MiningcoreApi")
        {
        }

        public SubAccountResponse CreateSubAccount(SubAccountRequest request)
        {
            LogTraceWithPrefix("Started");
            var setting = LocalConfig.Instance.GetSettings();
            CreateSubaccountResponse newAcc = null;
            ViaBtcUser user = null;
            try
            {
                if (string.IsNullOrEmpty(request.SubAccountName))
                    throw new ServiceException("SubAccountName shoulbe provided");

                user = CheckUser(setting, request.ApiKey);

                var bbaClient = new BBAClient(setting.BBAGatewayUrl, user.BBASettings.BBAGatewayApiKey, user.BBASettings.BBAGatewaySecret);
                var nftData = GetNftData(bbaClient, request.NftId)?.GetNFTsResult?.nfts?.FirstOrDefault();
                MissingValuesRedefinition(request, nftData);

                var apiKey = user.MiningcoreApiKey;
                var minincore = new MiningcoreClient.Client();
                newAcc = CreateOrFindAcc(request, user, minincore);

                var addressesRses = SetAllWithdrawAddresses(user, newAcc, request, minincore);

                var watcherUrl = $"{minincore.BaseUrl.TrimEnd('/')}/api/Observer/Workers?viewKey={newAcc.ViewKey}&poolId={request.WithdrawAddresses?.FirstOrDefault()?.Coin}";

                request.SubAccountDescription = newAcc.ApiKey;
                SaveHarvestData(bbaClient, request, newAcc.Login, user, newAcc.ViewKey, nftData?.harvestList);

                var warnMsg = string.Join("; ", addressesRses.Where(x => !string.IsNullOrWhiteSpace(x.Message)).Select(x => $"Coin: {x.Coin} > {x.Message}"));

                return new SubAccountResponse
                {
                    Message = string.IsNullOrWhiteSpace(warnMsg) ? "Success!" : warnMsg,
                    WatcherLink = watcherUrl,
                    UserId = newAcc.Login
                };
            }
            catch (ServiceException exc)
            {
                LogErrorWithPrefix($"- {exc.Message}. UserId - [{newAcc?.Login}]", exc);
                return new SubAccountResponse { Error = exc.Message, UserId = newAcc?.Login };
            }
            catch (Exception exc)
            {
                var id = Guid.NewGuid().ToString();
                LogErrorWithPrefix($"Error[{id}] - {exc.Message}. UserId - [{newAcc?.Login}]", exc);
                return new SubAccountResponse { Error = $"Internal Server Error. Error ID - {id}" };
            }
            finally
            {
                SaveConfig(user);
                if (user != null) user.IsBusy = false;
                LogTraceWithPrefix("Ended");
            }
        }

        private List<WithdrawAddress> SetAllWithdrawAddresses(ViaBtcUser user, CreateSubaccountResponse newAcc, SubAccountRequest request, Client minincore)
        {
            var allAddresses = GetWithdrawAddresses(request);
            FixAllAddresses(allAddresses, request);

            foreach (var a in allAddresses)
            {
                var reqBody = new SetWithdrawalSettingsRequest
                {
                    ApiKey = newAcc.ApiKey,
                    Address = a.Address,
                    Coin = a.Coin,
                    MinAmount = Convert.ToDecimal(a.MinimalPaymentAmount)
                };
                var res = MakeApiCallWithCheck(user, () => minincore.SetWithdrawalSettingsAsync(reqBody));
            }
            return allAddresses;
        }

        private CreateSubaccountResponse CreateOrFindAcc(SubAccountRequest request, ViaBtcUser user, Client minincore)
        {
            var reqBody = new CreateSubaccountRequest
            {
                ApiKey = user.MiningcoreApiKey,
                SubaccountName = request.SubAccountName,
            };
            var acc = MakeApiCallWithCheck(user, () => minincore.CreateSubaccountAsync(reqBody));
            return acc;
        }

        public string GetAccountBalance(GetAccountBalanceRequest request)
        {
            throw new NotImplementedException();
        }

        public AccountBalanceResponse GetAccountBalanceV2(GetAccountBalanceRequest request)
        {
            throw new NotImplementedException();
        }

        public string UpdateMinimalPayment(UpdateMinimalPaymentRequest request)
        {
            throw new NotImplementedException();
        }

        private readonly HashSet<string> _acceptedMessages = new HashSet<string>(StringComparer.InvariantCultureIgnoreCase) { "success", "profile generic error" };

        protected override void CheckResponseError(string methodName, object resp, ViaBtcUser user)
        {
            //BaseResponse response = (BaseResponse)resp;

            //if (response?.message == "access token expired")
            //    TokenInfo(user).ViaBtcTokenIsActive = false;

            //if (!string.IsNullOrEmpty(response?.message) && !_acceptedMessages.Contains(response?.message))
            //    throw new ServiceException(
            //        $"Error with {methodName}! Message [{response.message}]");
        }

        protected override EmailConfig EmailConfig(ViaBtcUser user) => user.EmcdEmailConfig;

        protected override string CheckEmailsFrom(ViaBtcUser user) => user.EmcdCheckEmailsFrom;

        protected override eNFTHarvestDataType CurrentPoolType() => eNFTHarvestDataType.Miningcore;

        protected override void FillHarvest(SubAccountRequest request, string userId, ViaBtcUser user, string accessKey, NFTHarvestData harvest)
        {
            harvest.accessKey = accessKey;
            harvest.type = CurrentPoolType();
            harvest.userID = userId;
            harvest.minimalPaymentAmount = request.MinimalPaymentAmount;
            harvest.accountName = request.SubAccountName;
            harvest.apiKey = request.SubAccountDescription;
            harvest.coinCode = request.MiningCoinCode;
        }

        protected override RequestTimes RequestTimes(ViaBtcUser user) => user.EmcdRequestTimes;

        protected override ViaBtcTokenInfo TokenInfo(ViaBtcUser user) => new ViaBtcTokenInfo { ViaBtcTokenIsActive = true, ViaBtcToken = "miningcore" };

        protected override string UpdateWithdrawalAddress(ViaBtcUser user, NFTHarvestData harvest, List<WithdrawAddress> withdrawAddresses)
        {
            var minincore = new MiningcoreClient.Client();
            foreach (var a in withdrawAddresses)
            {
                var reqBody = new SetWithdrawalSettingsRequest
                {
                    ApiKey = harvest.apiKey,
                    Address = a.Address,
                    Coin = a.Coin,
                    MinAmount = Convert.ToDecimal(harvest.minimalPaymentAmount)
                };
                var res = MakeApiCallWithCheck(user, () => minincore.SetWithdrawalSettingsAsync(reqBody));
            }
            return "ok";
        }
    }
}
