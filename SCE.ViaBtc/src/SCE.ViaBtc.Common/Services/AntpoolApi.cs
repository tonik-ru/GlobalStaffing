using SCE.ViaBtc.Common.Interfaces;
using SCE.ViaBtc.Common.Models;
using SCE.ViaBtc.Common.Models.Antpool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Services
{
    public class AntpoolApi : BaseApi, IViaBtcContractService
    {
        public AntpoolApi() : base("AntpoolApi")
        {
        }

        protected override void CheckResponseError(string methodName, object resp, ViaBtcUser user)
        {
            BaseResponse response = (BaseResponse)resp;
            if (response.code == 403
                || response.msg?.ToUpper() == "NEED_TO_LOGIN"
                || response.code == 2014
                || response.msg?.ToUpper() == "ERROR_FAIL_TO_AUTH")
                TokenInfo(user).ViaBtcTokenIsActive = false;

            if (string.Equals(response.msg, "ERROR_ALREADY_EXIST", StringComparison.InvariantCultureIgnoreCase))
                throw new ServiceException(
                    $"Account name already exists! Send [userId] or [ExistingSubAccountId] to update");
            if (!string.IsNullOrEmpty(response.msg))
                throw new ServiceException(
                    $"Error with {methodName}! Code [{response.code}]. Message [{response.msg}]");
        }

        private AccountItem FindExistingAccount(AntpoolClient antpool, string subAccountName, ViaBtcUser user, int id = 0)
        {
            var logPrefix = $"[{_serviceName}][{nameof(FindExistingAccount)}]";

            int page = 1;
            while (true)
            {
                var getAccountUsers = MakeApiCallWithCheck(user, () => antpool.GetAccountUsers(page));
                if (getAccountUsers.data == null || getAccountUsers.data.ItemList == null)
                    break;

                var existingAccount = getAccountUsers.data.ItemList.Find(i => id == 0 ? i.userId == subAccountName : id == i.id);
                if (existingAccount != null)
                {
                    return existingAccount;
                }

                if (getAccountUsers.data.pages >= page)
                    break;

                page++;
            }
            return null;
        }

        public SubAccountResponse CreateSubAccount(SubAccountRequest request)
        {
            var logPrefix = $"[{_serviceName}][{nameof(CreateSubAccount)}]";

            _logger?.LogTrace($"{logPrefix} Started");
            var setting = LocalConfig.Instance.GetSettings();
            AccountItem newAcc = null;
            ViaBtcUser user = null;
            try
            {
                if (string.IsNullOrEmpty(request.SubAccountName) && request.SubAccountId <= 0)
                    throw new ServiceException("SubAccountName shoulbe provided or at least SubAccountId should be greater than 0!");

                user = CheckUser(setting, request.ApiKey);

                var bbaClient = new BBAClient(setting.BBAGatewayUrl, user.BBASettings.BBAGatewayApiKey, user.BBASettings.BBAGatewaySecret);
                var nftData = GetNftData(bbaClient, request.NftId)?.GetNFTsResult?.nfts?.FirstOrDefault();
                MissingValuesRedefinition(request, nftData);

                var antpool = new AntpoolClient(TokenInfo(user).ViaBtcToken);
                newAcc = CreateOrFindAcc(request, user, antpool);
                request.SubAccountName = newAcc.userId;

                MakeApiCallWithCheck(user, () => antpool.SetUserId(new SetUserIdRequest { UserId = newAcc.userId }));
                CheckAndSwitchIfNeed(newAcc.userId, user, antpool);

                SetAllWithdrawAddresses(user, request, antpool);

                ApiSettings apiSettings = SetApiKey(user, antpool, newAcc.userId, FindHarvestForCurrentPool(nftData?.harvestList));

                SaveHarvestApiKeys(user, antpool, apiSettings);

                WatcherItem watcherItem = null;
                var existWatcherItem = FindExistWatcherItem(request, newAcc.userId, user, antpool);
                if (existWatcherItem != null)
                {
                    _logger?.LogTrace($"{logPrefix} Watcher already exist : {existWatcherItem.accessKey}");
                    watcherItem = existWatcherItem;
                }
                else
                {
                    watcherItem = CreateWatcherItem(request, newAcc.userId, user, antpool);
                    _logger?.LogTrace($"{logPrefix}[CreatedWatcher] : {watcherItem.accessKey}");
                }

                var watcherUrl = $"https://v3.antpool.com/observer?accessKey={watcherItem.accessKey}&coinType={GetWithdrawAddresses(request)?.FirstOrDefault()?.Coin?.ToUpper()}&observerUserId={request.SubAccountName}";

                SaveHarvestData(bbaClient, request, newAcc.userId, user, watcherItem.accessKey, nftData?.harvestList);

                return new SubAccountResponse
                {
                    SubAccountId = newAcc.id,
                    Message = "Success!",
                    WatcherLink = watcherUrl,
                    UserId = newAcc.userId,
                    ApiKey = apiSettings.apiKey,
                    ApiSecret = apiSettings.apiSecret,
                };
            }
            catch (ServiceException exc)
            {
                _logger?.LogError($"{logPrefix} - {exc.Message}. UserId - [{newAcc?.userId}] ({newAcc?.id ?? 0})", exc);
                return new SubAccountResponse { Error = exc.Message, SubAccountId = newAcc?.id ?? 0, UserId = newAcc?.userId };
            }
            catch (Exception exc)
            {
                var id = Guid.NewGuid().ToString();
                _logger?.LogError($"{logPrefix} Error[{id}] - {exc.Message}. UserId - [{newAcc?.userId}] ({newAcc?.id ?? 0})", exc);
                return new SubAccountResponse { Error = $"Internal Server Error. Error ID - {id}" };
            }
            finally
            {
                SaveConfig(user);
                if (user != null) user.IsBusy = false;
                _logger?.LogTrace($"{logPrefix} Ended");
            }
        }

        public override string UpdateWithdrawalAddress(ViaBtcUser user, NFTHarvestData harvest, List<WithdrawAddress> withdrawAddresses)
        {
            var antpool = new AntpoolClient(TokenInfo(user).ViaBtcToken);
            var request = new SubAccountRequest
            {
                SubAccountName = harvest.userID,
                MiningCoinCode = harvest.coinCode,
                MinimalPaymentAmount = harvest.minimalPaymentAmount,
                WithdrawAddresses = withdrawAddresses
            };
            SetAllWithdrawAddresses(user, request, antpool);
            return "ok";
        }

        protected override void FillHarvest(SubAccountRequest request, string userId, ViaBtcUser user, string accessKey, NFTHarvestData harvest)
        {
            harvest.accessKey = user.BBASettings.HarvestAntpoolDataAccessKey;
            harvest.type = CurrentPoolType();
            harvest.userID = userId;
            harvest.minimalPaymentAmount = request.MinimalPaymentAmount;
            harvest.accountName = accessKey;
            harvest.apiKey = user.BBASettings.HarvestAntpoolApiKey;
            harvest.coinCode = request.MiningCoinCode;
        }

        private void SaveHarvestApiKeys(ViaBtcUser user, AntpoolClient antpool, ApiSettings apiSettings)
        {
            try
            {
                //if (user.BBASettings.HarvestAntpoolDataType == 0) user.BBASettings.HarvestAntpoolDataType = 3; // 3 is eNFTHarvestDataType.Antpool
                user.BBASettings.HarvestAntpoolApiKey = apiSettings.apiKey;
                user.BBASettings.HarvestAntpoolDataAccessKey = apiSettings.apiSecret;
                SaveConfig(user);
            }
            catch (Exception ex)
            {
                try
                {
                    MakeApiCallWithCheck(user, () => antpool.DeleteApiKey(apiSettings.apiKey));
                }
                catch (Exception) { }
                throw new ServiceException($"Can't save api settings!", ex);
            }
        }

        private ApiSettings SetApiKey(ViaBtcUser user, AntpoolClient antpool, string userId, NFTHarvestData currentPoolHarvest)
        {
            CheckAndSwitchIfNeed(userId, user, antpool);
            GetApiSettingsResponse resp = null;
            if (currentPoolHarvest != null && !string.IsNullOrWhiteSpace(currentPoolHarvest.accessKey))
            {
                resp = MakeApiCallWithCheck(user, () => antpool.GetApiSettings());
                var existApi = resp?.data?.items?.OrderByDescending(x => x.id).FirstOrDefault(x => x.apiKey == currentPoolHarvest.apiKey);
                if (existApi != null)
                {
                    existApi.apiSecret = currentPoolHarvest.accessKey;
                    return existApi;
                }
            }

            MakeApiCallWithCheck(user, () => antpool.GenerateApiKey(userId));
            resp = MakeApiCallWithCheck(user, () => antpool.GetApiSettings());
            var createdApi = resp?.data?.items?.OrderByDescending(x => x.id).FirstOrDefault(x => x.userId == userId && x.apiSecret != "Hidden");
            if (createdApi == null)
                throw new ServiceException($"Can't create api for user: {userId}");
            MakeApiCallWithCheck(user, () => antpool.ActivateApiKey(createdApi.apiKey, userId));
            Retry(() => // we are waiting for the changes to be applied on the server
            {
                resp = MakeApiCallWithCheck(user, () => antpool.GetApiSettings());
                var activatedApi = resp?.data?.items?.OrderByDescending(x => x.id).FirstOrDefault(x => x.apiKey == createdApi.apiKey);
                if (activatedApi == null)
                    throw new ServiceException($"Can't find created api for user: {userId}, apiKey {createdApi.apiKey}");
                if (activatedApi.activateFlag != "1")
                    throw new ServiceException($"Can't activate created api for user: {userId}, apiKey {createdApi.apiKey}");
            }, 5, TimeSpan.FromSeconds(10));
            return createdApi;
        }

        private void CheckAndSwitchIfNeed(string userId, ViaBtcUser user, AntpoolClient antpool)
        {
            var getUserInfo = MakeApiCallWithCheck(user, () => antpool.GetUserInfo());
            if (getUserInfo.data.userId != userId)
            {
                MakeApiCallWithCheck(user, () => antpool.SetUserId(new SetUserIdRequest { UserId = userId }));

                getUserInfo = MakeApiCallWithCheck(user, () => antpool.GetUserInfo());
                CheckUserCnanges(userId, getUserInfo.data);
            }
        }

        private static void CheckUserCnanges(string subAccName, UserInfoData userInfo)
        {
            if (userInfo?.userId != subAccName) throw new ServiceException($"Can't change userID on website! Please repeat later with userId: [{userInfo.userId}] ({userInfo.email})");
        }

        private WatcherItem FindExistWatcherItem(SubAccountRequest request, string userId, ViaBtcUser user, AntpoolClient antpool)
        {
            var logPrefix = $"[{_serviceName}][{nameof(FindExistWatcherItem)}]";
            _logger?.LogTrace($"{logPrefix} UserId: {userId}");

            List<WatcherItem> watcherLinks = GetAllWatcherIetms(request.SubAccountName, user, antpool);
            return watcherLinks?.FirstOrDefault(x => x.remark.ToLower() == request.SubAccountDescription.ToLower() && x.userId == request.SubAccountName);
        }

        private WatcherItem CreateWatcherItem(SubAccountRequest request, string userId, ViaBtcUser user, AntpoolClient antpool)
        {
            var logPrefix = $"[{_serviceName}][{nameof(CreateWatcherItem)}]";

            _logger?.LogTrace($"{logPrefix} UserId: {userId}");
            string remark = Regex.Replace(request.SubAccountDescription ?? $"{userId}", @"[^a-zA-Z0-9@+#/$*_]", "");
            MakeApiCallWithCheck(user, () => antpool.CreateWatcher(new CreateWatcherRequest
            {
                coinType = "BTC",
                permissions = "dashboard,recv,worker,pay",
                userId = userId,
                remark = remark
            }));

            List<WatcherItem> watcherLinks = GetAllWatcherIetms(request.SubAccountName, user, antpool);

            //var allAddresses = GetWithdrawAddresses(request);

            var newWatcherItem = watcherLinks.OrderByDescending(x => x.createTime).FirstOrDefault(x => x.userId == request.SubAccountName && x.remark == remark);
            if (newWatcherItem == null)
                throw new ServiceException("Can't find created Watcher Link!");
            return newWatcherItem;
            //return string.Join(",", allAddresses.Select(x => $"https://v3.antpool.com/observer?accessKey={newWatcherItem.accessKey}&coinType={x.Coin.ToUpper()}&observerUserId={request.SubAccountName}"));
        }

        private List<WatcherItem> GetAllWatcherIetms(string userId, ViaBtcUser user, AntpoolClient antpool)
        {
            var watcherLinks = new List<WatcherItem>();

            int page = 1;
            while (true)
            {
                var watchersBatch = MakeApiCallWithCheck(user, () => antpool.GetWatcherlinks(page, userId, "BTC"));

                watcherLinks.AddRange(watchersBatch.data.ItemList);
                if (watchersBatch.data.pages <= page)
                    break;
                else
                    page++;
            }

            return watcherLinks;
        }

        private AccountItem CreateOrFindAcc(SubAccountRequest request, ViaBtcUser user, AntpoolClient antpool)
        {
            var logPrefix = $"[{_serviceName}][{nameof(CreateOrFindAcc)}]";

            AccountItem newAcc;
            _logger?.LogTrace($"{logPrefix} Antpool try to find exist Account");

            if (request.SubAccountId == 0)
            {
                newAcc = FindExistingAccount(antpool, request.SubAccountName, user);
                if (newAcc == null)
                {
                    MakeApiCallWithCheck(user, () => antpool.CreateSubAccount(request.SubAccountName));
                    newAcc = FindExistingAccount(antpool, request.SubAccountName, user);
                    if (newAcc == null)
                        throw new ServiceException("Can't create Sub Account!");
                    user.AntpoolSomeAccToPushApis = newAcc.id;
                }
            }
            else
            {
                var userId = ExtractUserId(null, request.SubAccountId, antpool, user);
                newAcc = new AccountItem { userId = userId, id = request.SubAccountId };
            }
            return newAcc;
        }

        private decimal FixSpecificMinAmount(decimal curMinValue, AccountWithdrawalSettingsItem currentAddresses)
        {
            if (currentAddresses.miniPaymentSystem.HasValue && curMinValue < currentAddresses.miniPaymentSystem)
                return (decimal)currentAddresses.miniPaymentSystem;
            return curMinValue;
        }

        private bool CheckExistMergeWallet(MergeWalletData mergeWalletData, MergeAddressRequest mergeAddressRequest)
        {
            return (mergeWalletData.coinType == mergeAddressRequest.coinType
                && mergeWalletData.mergeCoin == mergeAddressRequest.mergeCoin
                && mergeWalletData.userId == mergeAddressRequest.userId
                && mergeWalletData.wallet == mergeAddressRequest.wallet);
        }

        private static Dictionary<string, string> _mergeCoins = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "DOGE", "DOC" },
            { "LKY", "LKY" },
            { "PEP", "PEP" },
            { "JKC", "JKC" },
        };

        private DateTime ProcessMergeCoin(ViaBtcUser user, AntpoolClient antpool, IEmailService emailService, DateTime receivedFrom, MergeCoinDTO mergeCoinDto)
        {
            var logPrefix = $"[{_serviceName}][{nameof(ProcessMergeCoin)}]";

            var mergeAddrReq = new MergeAddressRequest
            {
                coinType = mergeCoinDto.CoinType,
                mergeCoin = mergeCoinDto.MergeCoin,
                userId = mergeCoinDto.UserID,
                wallet = mergeCoinDto.Address,
            };
            var curDogeWallet = MakeApiCallWithCheck(user, () => antpool.GetAccountMergeWallet(mergeCoinDto.UserID, mergeCoinDto.CoinType, mergeCoinDto.MergeCoin));
            if (CheckExistMergeWallet(curDogeWallet.data, mergeAddrReq))
            {
                _logger?.LogTrace($"{logPrefix} {mergeCoinDto.CoinName} already has the required merged address => {mergeCoinDto.Address}");
                return receivedFrom;
            }

            RequestTimes(user).LastEmailRequestTime = DateTime.Now;
            MakeApiCallWithCheck(user, () => antpool.MergeAddress(mergeAddrReq));
            receivedFrom = ProcessAndValidateEmail(user, antpool, emailService, receivedFrom, mergeCoinDto.MergeCoin, mergeCoinDto.Address);

            Retry(() => // we are waiting for the changes to be applied on the server
            {
                curDogeWallet = MakeApiCallWithCheck(user, () => antpool.GetAccountMergeWallet(mergeCoinDto.UserID, mergeAddrReq.coinType, mergeAddrReq.mergeCoin));
                if (!CheckExistMergeWallet(curDogeWallet.data, mergeAddrReq))
                    throw new ServiceException($"failed to install Merge Address [{mergeAddrReq?.coinType} / {mergeCoinDto.Address} / {mergeAddrReq.mergeCoin}]!");
            }, 5, TimeSpan.FromSeconds(10));

            return receivedFrom;
        }

        public void SetAllWithdrawAddresses(ViaBtcUser user, SubAccountRequest request, AntpoolClient antpool)
        {
            var logPrefix = $"[{_serviceName}][{nameof(SetAllWithdrawAddresses)}]";

            List<AccountWithdrawalSettingsItem> currentAddresses = null;

            var allAddresses = GetWithdrawAddresses(request);
            FixAllAddresses(allAddresses, request);

            var emailService = EmailServiceFactory.CreateEmailService(_logger, EmailConfig(user), () => SaveConfig(user));
            var receivedFrom = GetReceiveFrom(user, emailService);

            foreach (var a in allAddresses)
            {
                var coin = a.Coin.ToUpper();

                if (coin == "KDA") FixKDAAddress(a);

                CheckAndSwitchIfNeed(request.SubAccountName, user, antpool);
                //MakeApiCallWithCheck(user, () => antpool.SetUserId(new SetUserIdRequest { CoinType = coin, UserId = request.SubAccountName }));

                var minPaymentAmount = Convert.ToDecimal(a.MinimalPaymentAmount);
                var curCoinAddress = currentAddresses == null ?
                    GetCoinWithdrawalSettings(user, coin, antpool, request.SubAccountName, out currentAddresses) :
                    currentAddresses.FirstOrDefault(x => x.coinType.ToUpper() == coin);
                if (curCoinAddress == null)
                {
                    if (_mergeCoins.TryGetValue(coin, out var mergeCoin))
                        receivedFrom = ProcessMergeCoin(user, antpool, emailService, receivedFrom, new MergeCoinDTO
                        {
                            Address = a.Address,
                            UserID = request.SubAccountName,
                            CoinName = coin,
                            CoinType = "LTC",
                            MergeCoin = mergeCoin,
                        });
                    else
                        _logger?.LogTrace($"{logPrefix} Unsupported coin could not be setted. Coin: {coin}");
                    continue;
                }
                minPaymentAmount = FixSpecificMinAmount(minPaymentAmount, curCoinAddress);
                bool alreadySetup = false;
                bool alreadyAddress = false;
                bool alreadyMinPayments = false;

                if (curCoinAddress?.wallet == a.Address)
                {
                    _logger?.LogTrace($"{logPrefix} {a.Coin} already has the required address => {curCoinAddress.wallet}");
                    alreadyAddress = true;
                }
                else
                {
                    RequestTimes(user).LastEmailRequestTime = DateTime.Now;
                    MakeApiCallWithCheck(user, () => antpool.WithdrawAddress(new WithdrawAddressRequest
                    {
                        coinType = coin,
                        miniPayment = minPaymentAmount,
                        payMethod = DefinePayMethod(coin),
                        userId = request.SubAccountName,
                        wallet = a.Address,
                    }));
                    receivedFrom = ProcessAndValidateEmail(user, antpool, emailService, receivedFrom, coin, a.Address);
                    alreadySetup = true;
                }

                if (!alreadySetup)
                {
                    if (curCoinAddress?.miniPayment == minPaymentAmount)
                    {
                        _logger?.LogTrace($"{logPrefix} {a.Coin} already has the required minimal payment => {curCoinAddress.miniPayment}");
                        alreadyMinPayments = true;
                    }
                    else
                        MakeApiCallWithCheck(user, () => antpool.WithdrawAddress(new WithdrawAddressRequest
                        {
                            coinType = coin,
                            miniPayment = minPaymentAmount,
                            payMethod = DefinePayMethod(coin),
                            userId = request.SubAccountName,
                            wallet = a.Address,
                        }));
                }

                if (alreadyAddress && alreadyMinPayments) continue;
                Retry(() => // we are waiting for the changes to be applied on the server
                {
                    curCoinAddress = GetCoinWithdrawalSettings(user, coin, antpool, request.SubAccountName, out currentAddresses);
                    CheckMinPaymentAndAddress(curCoinAddress, minPaymentAmount, a.Address);
                }, 5, TimeSpan.FromSeconds(10));
            }
            emailService.Disconnect();
        }

        private string DefinePayMethod(string coin)
        {
            switch (coin.ToUpper())
            {
                case "KDA":
                case "LTC":
                    return "PPS";
                case "BTC":
                case "KAS":
                    return "PPLNS";
                default:
                    return "FPPS";
            }
        }

        private DateTime ProcessAndValidateEmail(ViaBtcUser user, AntpoolClient antpool, IEmailService emailService, DateTime receivedFrom, string coin, string address)
        {
            var emailCode = GetEmailCode(emailService,
                                                             user,
                                                             receivedFrom,
                                                             "AntPool Account Modify",
                                                             /*language = regex */ $@"{address}.*?token=(.*?)""");
            RequestTimes(user).LastEmailReceiveTime = receivedFrom = emailService.LastMessageDate;
            MakeApiCallWithCheck(user, () => antpool.EmailValidate(coin, emailCode));
            return receivedFrom;
        }

        public string GetAccountBalance(GetAccountBalanceRequest request)
        {
            throw new NotImplementedException();
        }

        private string ExtractUserId(string userId, int subAccountId, AntpoolClient antpool, ViaBtcUser user)
        {
            if (string.IsNullOrWhiteSpace(userId) && subAccountId <= 0)
                throw new ServiceException("UserId shoulbe provided or at least SubAccountId should be greater than 0!");

            if (string.IsNullOrWhiteSpace(userId))
            {
                var acc = FindExistingAccount(antpool, null, user, subAccountId);
                if (acc == null)
                    throw new ServiceException($"Can't find account with id: {subAccountId}");
                userId = acc.userId;
            }
            return userId;
        }

        private void SetUserIdAndCoin(ViaBtcUser user, AntpoolClient antpool, string userId, string coinType)
        {
            MakeApiCallWithCheck(user, () => antpool.SetUserId(new SetUserIdRequest { UserId = userId, CoinType = coinType.ToUpper() }));
            MakeApiCallWithCheck(user, () => antpool.SetCoinType(coinType.ToUpper()));

            var currenUserRes = MakeApiCallWithCheck(user, () => antpool.GetUserInfo());
            CheckUserCnanges(userId, currenUserRes.data);

            if (!currenUserRes.data.coinType.Equals(coinType, StringComparison.OrdinalIgnoreCase))
                throw new ServiceException($"Can't change coinType on website! Please repeat later with userId: [{currenUserRes.data.userId}] ({currenUserRes.data.email})");
        }

        public AccountBalanceResponse GetAccountBalanceV2(GetAccountBalanceRequest request)
        {
            throw new NotImplementedException();
        }

        private AccountWithdrawalSettingsItem GetCoinWithdrawalSettings(ViaBtcUser user, string coin, AntpoolClient antpool, string userId, out List<AccountWithdrawalSettingsItem> coinsWithdrawalSettings)
        {
            coinsWithdrawalSettings = MakeApiCallWithCheck(user, () => antpool.GetAccountWithdrawalSettings(userId))?.data?.items;
            var curCoinAddress = coinsWithdrawalSettings?.FirstOrDefault(x => x.coinType.ToUpper() == coin.ToUpper());
            return curCoinAddress;
        }

        private void CheckMinPaymentAndAddress(AccountWithdrawalSettingsItem coinSetting, decimal minPayment, string address)
        {
            if (coinSetting?.wallet?.ToLower() != address.ToLower() || coinSetting?.miniPayment != minPayment)
                throw new ServiceException($"failed to install Withdraw Address [{coinSetting?.coinType} / {address} / {minPayment}]!");
        }

        public string UpdateMinimalPayment(UpdateMinimalPaymentRequest request)
        {
            var logPrefix = $"[{_serviceName}][{nameof(UpdateMinimalPayment)}]";

            _logger?.LogTrace($"{logPrefix} Started");
            var setting = LocalConfig.Instance.GetSettings();
            ViaBtcUser user = null;
            try
            {
                var coin = request.Coin?.ToUpper() ?? "BTC";
                var minPaymentAmount = Convert.ToDecimal(request.MinimalPaymentAmount);

                user = CheckUser(setting, request.ApiKey);
                var antpool = new AntpoolClient(TokenInfo(user).ViaBtcToken);

                var userId = ExtractUserId(request.UserId, request.SubAccountId, antpool, user);
                var curCoinAddress = GetCoinWithdrawalSettings(user, coin, antpool, userId, out _);
                if (curCoinAddress == null)
                    throw new ServiceException($"Can't find Withrawal setting for {coin}!");
                var resp = MakeApiCallWithCheck(user, () => antpool.WithdrawAddress(new WithdrawAddressRequest
                {
                    coinType = coin,
                    miniPayment = minPaymentAmount,
                    payMethod = DefinePayMethod(coin),
                    userId = userId,
                    wallet = curCoinAddress.wallet,
                }));

                curCoinAddress = GetCoinWithdrawalSettings(user, coin, antpool, userId, out _);
                CheckMinPaymentAndAddress(curCoinAddress, minPaymentAmount, curCoinAddress?.wallet);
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

        public override void RefreshToken(string apiKey)
        {
            var logPrefix = $"[{_serviceName}][{nameof(RefreshToken)}]";

            ViaBtcUser user = null;
            var wasBusy = false;
            try
            {
                var setting = LocalConfig.Instance.GetSettings();

                user = CheckUser(setting, apiKey);

                ViaBtcTokenInfo token = TokenInfo(user);
                if ((DateTime.Now - GetLastRequestTime(user)).TotalMinutes < token.RefreshIntervalMinutes)
                    return;

                _logger?.LogTrace($"{logPrefix} Started");

                var antpool = new AntpoolClient(token.ViaBtcToken);
                MakeApiCallWithCheck(user, () => antpool.GetUserInfo());

                _logger?.LogTrace($"{logPrefix} Ended");
            }
            catch (ServiceException exc)
            {
                if (exc.IsBusyException)
                {
                    _logger?.LogTrace($"{logPrefix} the user is busy, so it does not require an update");
                    wasBusy = true;
                    return;
                }
                else if (exc.IsNotValidTokenException) // we will not clutter the logs
                    return;
                else
                    throw;
            }
            catch (Exception exc)
            {
                _logger?.LogError($"{logPrefix} Error - {exc.Message}", exc);
                throw new ServiceException(exc.Message);
            }
            finally
            {
                if (user != null && !wasBusy) user.IsBusy = false;
            }
        }

        protected override EmailConfig EmailConfig(ViaBtcUser user) => user.AntpoolEmailConfig;

        protected override ViaBtcTokenInfo TokenInfo(ViaBtcUser user) => user.AntpoolTokenInfo;

        protected override RequestTimes RequestTimes(ViaBtcUser user) => user.AntpoolRequestTimes;

        protected override string CheckEmailsFrom(ViaBtcUser user) => user.AntpoolCheckEmailsFrom;

        protected override eNFTHarvestDataType CurrentPoolType() => eNFTHarvestDataType.Antpool;
    }
}
