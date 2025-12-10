using ActiveUp.Net.Security.OpenPGP.Packets;
using F2Pool;
using F2Pool.Model;
using F2Pool.Model.V1;
using F2Pool.Model.Web;
using SCE.ViaBtc.Common.Interfaces;
using SCE.ViaBtc.Common.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Telegram.Bot.Types;

namespace SCE.ViaBtc.Common.Services
{
    public class F2PoolApi : BaseApi, IViaBtcContractService
    {
        public F2PoolApi() : base("F2PoolApi")
        {
        }

        public SubAccountResponse CreateSubAccount(SubAccountRequest request)
        {
            var logPrefix = $"[{_serviceName}][{nameof(CreateSubAccount)}]";

            _logger?.LogTrace($"{logPrefix} Started");
            var setting = LocalConfig.Instance.GetSettings();
            MiningUserInfo newAcc = null;
            ViaBtcUser user = null;
            try
            {
                if (string.IsNullOrEmpty(request.SubAccountName))
                    throw new ServiceException("SubAccountName shoulbe provided!");

                user = CheckUser(setting, request.ApiKey);

                var bbaClient = new BBAClient(setting.BBAGatewayUrl, user.BBASettings.BBAGatewayApiKey, user.BBASettings.BBAGatewaySecret);
                var nftData = GetNftData(bbaClient, request.NftId)?.GetNFTsResult?.nfts?.FirstOrDefault();
                MissingValuesRedefinition(request, nftData);

                //var f2pool = new F2Pool.ApiClient(TokenInfo(user).ViaBtcToken);
                var f2pool = new F2Pool.ApiClient(user.BBASettings.HarvestF2PoolApiKey);
                newAcc = CreateOrFindAcc(request, user, f2pool);

                SetAllWithdrawAddresses(user, request, f2pool, newAcc);

                ReadOnlyPage watcherItem = null;
                var existWatcherItem = newAcc.pages?.Where(x => x.page_name == request.SubAccountDescription).FirstOrDefault();
                if (existWatcherItem != null)
                {
                    _logger?.LogTrace($"{logPrefix} Watcher already exist : {existWatcherItem.key}");
                    watcherItem = existWatcherItem;
                }
                else
                {
                    watcherItem = MakeApiCallWithCheck(user, () => f2pool.CreateReadOnlyPage(newAcc.mining_user_name,
                                                                                             request.SubAccountDescription,
                                                                                             "1,3,4"))?.page;
                    _logger?.LogTrace($"{logPrefix}[CreatedWatcher] : {watcherItem.key}");
                }

                var watcherUrl = $"https://www.f2pool.com/mining-user/{watcherItem.key}?user_name={newAcc.mining_user_name}";

                SaveHarvestData(bbaClient, request, newAcc.mining_user_name, user, watcherItem.key, nftData?.harvestList);

                return new SubAccountResponse
                {
                    SubAccountId = 0,
                    Message = "Success!",
                    WatcherLink = watcherUrl,
                    UserId = newAcc.mining_user_name
                };
            }
            catch (ServiceException exc)
            {
                _logger?.LogError($"{logPrefix} - {exc.Message}. UserId - [{newAcc?.mining_user_name}]", exc);
                return new SubAccountResponse { Error = exc.Message, UserId = newAcc?.mining_user_name };
            }
            catch (Exception exc)
            {
                var id = Guid.NewGuid().ToString();
                _logger?.LogError($"{logPrefix} Error[{id}] - {exc.Message}. UserId - [{newAcc?.mining_user_name}]", exc);
                return new SubAccountResponse { Error = $"Internal Server Error. Error ID - {id}" };
            }
            finally
            {
                SaveConfig(user);
                if (user != null) user.IsBusy = false;
                _logger?.LogTrace($"{logPrefix} Ended");
            }
        }

        private string GetCurrency(string coin)
        {
            var currecy = CoinsMapper.GetCurrency(coin);
            if (currecy == null)
                throw new ServiceException($"Unsupported coin: {coin}, supported coins: {String.Join(",", CoinsMapper.GetSupportedCoins())}");
            return currecy;
        }

        private void SetWalletViaWeb(ViaBtcUser user, string userName, string currency, string address, string coin)
        {
            var webApiClient = new F2Pool.WebApiClient(user.F2PoolTokenInfo.ViaBtcToken);
            RequestTimes(user).LastEmailRequestTime = DateTime.Now;
            try
            {
                MakeApiCallWithCheck(user, () => webApiClient.ChangeAddress(new F2Pool.Model.Web.ChangeAddressRequest
                {
                    account = userName,
                    address = address,
                    currency = currency,
                    two_factor_auth_code = GuardService.ComputeCode(user.F2PoolGuardSecretKey)
                }));
            }
            catch (ServiceException exs)
            {
                if (!exs.Message.Contains("Another change request in being processed"))
                    throw;
                MakeApiCallWithCheck(user, () => webApiClient.CancelChangeAddress(new F2Pool.Model.Web.ChangeAddressRequest
                {
                    account = userName,
                    currency = currency
                }));

                MakeApiCallWithCheck(user, () => webApiClient.ChangeAddress(new F2Pool.Model.Web.ChangeAddressRequest
                {
                    account = userName,
                    address = address,
                    currency = currency,
                    two_factor_auth_code = GuardService.ComputeCode(user.F2PoolGuardSecretKey)
                }));
            }
            IEmailService emailService = null;
            try
            {
                emailService = EmailServiceFactory.CreateEmailService(_logger, EmailConfig(user), () => SaveConfig(user));
                var receivedFrom = GetReceiveFrom(user, emailService);
                ProcessAndValidateEmail(user, webApiClient, emailService, receivedFrom, coin, address, currency, userName);

                Retry(() => // we are waiting for the changes to be applied on the server
                {
                    var curDogeWallet = MakeApiCallWithCheck(user, () => webApiClient.LoadWallet(userName, currency));
                    if (curDogeWallet?.data?.address.ToLower() != address.ToLower())
                        throw new ServiceException($"failed to install Address [{currency} / {address} / {coin}]!");
                }, 5, TimeSpan.FromSeconds(10));
            }
            finally
            {
                emailService?.Disconnect();
            }
        }

        private DateTime ProcessAndValidateEmail(ViaBtcUser user, F2Pool.WebApiClient client, IEmailService emailService, DateTime receivedFrom, string coin, string address, string currency, string userName)
        {
            var emailCode = GetEmailCode(emailService,
                                                            user,
                                                            receivedFrom,
                                                            $"[F2Pool] {coin.ToUpper()} Address Change",
                                                            /*language = regex */ $@"https://www.f2pool.com(.*?{userName}.*?currency={currency})");
            RequestTimes(user).LastEmailReceiveTime = receivedFrom = emailService.LastMessageDate;
            MakeApiCallWithCheck(user, () => client.EmailValidate(emailCode));
            return receivedFrom;
        }

        private List<WithdrawAddress> FixDoubleCoins(List<WithdrawAddress> addresses)
        {
            var res = new List<WithdrawAddress>();
            foreach (var item in addresses)
            {
                var coinIndex = res.FindIndex(x=>x.Coin.ToLower() == item.Coin.ToLower());
                if (coinIndex < 0)
                    res.Add(item);
                else
                    res[coinIndex] = item;
            }
            return res;
        }

        private static readonly HashSet<string> _webCoins = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "zilliqa-etc",
            "luckycoin",
            "pepecoin",
            "junkcoin",
        };

        private void SetAllWithdrawAddresses(ViaBtcUser user, SubAccountRequest request, ApiClient f2pool, MiningUserInfo miningUserInfo)
        {
            var logPrefix = $"[{_serviceName}][{nameof(SetAllWithdrawAddresses)}]";

            var allAddresses = GetWithdrawAddresses(request);
            FixAllAddresses(allAddresses, request);
            allAddresses = FixDoubleCoins(allAddresses);

            var walletsEditAddress = new List<Wallet>();

            foreach (var a in allAddresses)
            {
                var coin = a.Coin.ToUpper();

                if (coin == "KDA") FixKDAAddress(a);

                var currency = GetCurrency(coin);

                var curCoinValue = miningUserInfo.wallets?.FirstOrDefault(x => x.currency == currency);

                if (curCoinValue?.address.ToLower() == a.Address.ToLower())
                    _logger?.LogTrace($"{logPrefix} {a.Coin} already has the required address => {curCoinValue.address}");
                else
                {
                    if (_webCoins.Contains(currency))
                        SetWalletViaWeb(user, miningUserInfo.mining_user_name, currency, a.Address, coin);
                    else
                        walletsEditAddress.Add(new Wallet { address = a.Address, currency = currency });
                }

                var minimalPaymentAmount = CoinsMapper.GetApproximateMinAmount(coin, a.MinimalPaymentAmount);
                if (minimalPaymentAmount == 0) continue;
                if (curCoinValue?.threshold == a.MinimalPaymentAmount)
                    _logger?.LogTrace($"{logPrefix} {a.Coin} already has the required minimal payment => {curCoinValue.threshold}");
                else
                {
                    var thr = MakeApiCallWithCheck(user, () => f2pool.ChangePayoutThreshold(miningUserInfo.mining_user_name, currency, minimalPaymentAmount.ToString()));
                    if (thr.threshold != minimalPaymentAmount.ToString())
                        throw new ServiceException($"failed to install the nearest threshold amount [{coin} / {minimalPaymentAmount} (requested: {a.MinimalPaymentAmount})]!");
                }
            }

            if (walletsEditAddress.Count > 0)
            {
                var addressResult = MakeApiCallWithCheck(user, () => f2pool.ModifyWalletAddress(miningUserInfo.mining_user_name, walletsEditAddress));
                foreach (var wallet in walletsEditAddress)
                {
                    if (!addressResult.results.TryGetValue(miningUserInfo.mining_user_name, out var walletData)
                        || walletData?.wallet_result?.FirstOrDefault(x => x.currency == wallet.currency)?.address != wallet.address)
                        throw new ServiceException($"failed to install the address [{wallet.currency} / {wallet.address}]!");
                }
            }
        }

        private MiningUserInfo CreateOrFindAcc(SubAccountRequest request, ViaBtcUser user, ApiClient f2pool)
        {
            var logPrefix = $"[{_serviceName}][{nameof(CreateOrFindAcc)}]";
            _logger?.LogTrace($"{logPrefix} Antpool try to find exist Account");

            request.SubAccountName = request.SubAccountName.ToLower();

            var existAccount = MakeApiCallWithCheck(user, () => f2pool.GetMiningAccountList())
                ?.mining_user_list
                ?.FirstOrDefault(x => x.mining_user_name.ToLower() == request.SubAccountName);
            if (existAccount != null) return existAccount;
            return MakeApiCallWithCheck(user, () => f2pool.AddNewMiningAccount(request.SubAccountName));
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
            var logPrefix = $"[{_serviceName}][{nameof(UpdateMinimalPayment)}]";

            _logger?.LogTrace($"{logPrefix} Started");
            var setting = LocalConfig.Instance.GetSettings();
            ViaBtcUser user = null;
            try
            {
                if (string.IsNullOrEmpty(request.UserId))
                    throw new ServiceException("UserId shoulbe provided!");
                var currecy = GetCurrency(request.Coin);

                var minimalPaymentAmount = CoinsMapper.GetApproximateMinAmount(request.Coin, request.MinimalPaymentAmount);
                if (minimalPaymentAmount == 0)
                    throw new ServiceException("Unsupported value of minimal payment or it could not be settet for this currency");

                user = CheckUser(setting, request.ApiKey);
                //var f2pool = new F2Pool.ApiClient(TokenInfo(user).ViaBtcToken);
                var f2pool = new F2Pool.ApiClient(user.BBASettings.HarvestF2PoolApiKey);

                var resp = MakeApiCallWithCheck(user, () => f2pool.ChangePayoutThreshold(request.UserId, currecy, minimalPaymentAmount.ToString()));
                return SerializerService.SerializeJson(resp);
            }
            catch (ServiceException exc)
            {
                return exc.Message;
            }
            catch (Exception exc)
            {
                _logger?.LogError($"{logPrefix} Error - {exc.Message}", exc);
                return exc.Message;
            }
            finally
            {
                if (user != null) user.IsBusy = false;
                _logger?.LogTrace($"{logPrefix} Ended");
            }
        }

        protected override void CheckResponseError(string methodName, object resp, ViaBtcUser user)
        {
            if (resp is BaseResponse v2response)
            {
                if (v2response.code == 403)
                    TokenInfo(user).ViaBtcTokenIsActive = false;

                if (!string.IsNullOrEmpty(v2response.msg))
                    throw new ServiceException(
                        $"Error with {methodName}! Code [{v2response.code}]. Message [{v2response.msg}]");
            }
            else if (resp is BaseV1Response v1response)
            {
                if (v1response.error?.code == 403)
                    TokenInfo(user).ViaBtcTokenIsActive = false;

                if (!string.IsNullOrEmpty(v1response?.error?.message))
                    throw new ServiceException(
                        $"Error with {methodName}! Code [{v1response?.error?.code}]. Message [{v1response.error.message}]");
            }
            else if (resp is BaseWebResponse webresponse)
            {
                if (!string.IsNullOrEmpty(webresponse?.ErrorReason))
                    throw new ServiceException(
                        $"Error with {methodName}! Message [{webresponse.ErrorReason}]");
            }
        }

        protected override eNFTHarvestDataType CurrentPoolType() => eNFTHarvestDataType.F2Pool;

        protected override void FillHarvest(SubAccountRequest request, string userId, ViaBtcUser user, string accessKey, NFTHarvestData harvest)
        {
            harvest.accessKey = accessKey;
            harvest.type = CurrentPoolType();
            harvest.userID = userId;
            harvest.minimalPaymentAmount = request.MinimalPaymentAmount;
            harvest.accountName = userId;
            harvest.apiKey = user.BBASettings.HarvestF2PoolApiKey;
            harvest.coinCode = request.MiningCoinCode;
        }

        protected override RequestTimes RequestTimes(ViaBtcUser user) => user.F2PoolRequestTimes;

        protected override ViaBtcTokenInfo TokenInfo(ViaBtcUser user) => user.F2PoolTokenInfo;

        protected override EmailConfig EmailConfig(ViaBtcUser user) => user.F2PoolEmailConfig;

        protected override string CheckEmailsFrom(ViaBtcUser user) => user.F2PoolCheckEmailsFrom;
    }
}
