#region using

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Threading;
using SCE.ViaBtc.Common.Interfaces;
using SCE.ViaBtc.Common.Models;
using SCE.ViaBtc.Common.Models.ViaBtc;

#endregion

namespace SCE.ViaBtc.Common.Services
{
    public class ViaBtcApiImp : BaseApi, IViaBtcContractService
    {
        public ViaBtcApiImp() : base("ViaBtcApi")
        {
        }
        #region Help Methods
        protected override void CheckResponseError(string methodName, object resp, ViaBtcUser user)
        {
            BaseResponse response = (BaseResponse)resp;
            if (response.Code == 401)
                TokenInfo(user).ViaBtcTokenIsActive = false;

            if (string.Equals(response.Message, "Account name already exists"))
                throw new ServiceException(
                    $"Account name already exists! Send [ExistingSubAccountId] to update");
            if (!string.Equals(response.Message, "OK") && !SetWarning(response))
                throw new ServiceException(
                    $"Error with {methodName}! Code [{response.Code}]. Message [{response.Message}]");
        }

        private bool SetWarning(BaseResponse response)
        {
            if (response.Message == "Automatic withdrawal is not available")
            {
                response.Message = $"Warning: {response.Message}";
                return true;
            }
            return false;
        }

        private int GetExistingAccountId(ViaBtcClient viaBtc, string subAccountName, ViaBtcUser user)
        {
            int existingAccountId = 0;
            int page = 1;
            while (true)
            {
                var getAccountUsers = MakeApiCallWithCheck(user, () => viaBtc.GetAccountUsers(page));
                if (getAccountUsers.data == null)
                    break;

                var existingAccount = getAccountUsers.data.data.Find(i => i.account == subAccountName);
                if (existingAccount != null)
                {
                    existingAccountId = existingAccount.id;
                    break;
                }

                if (!getAccountUsers.data.has_next)
                    break;

                page++;
            }
            return existingAccountId;
        }

        private WatcherData GetExistingWatcher(ViaBtcClient viaBtc, string subAccountName, string description, ViaBtcUser user)
        {
            int page = 1;
            while (true)
            {
                var getAccountUsers = MakeApiCallWithCheck(user, () => viaBtc.GetWatchers(page));
                if (getAccountUsers.data == null)
                    break;

                var existingWatcher = getAccountUsers.data.data.Find(i => i.name.ToLower() == subAccountName.ToLower() && i.remark.ToLower() == description.ToLower());
                if (existingWatcher != null)
                {
                    return existingWatcher;
                }

                if (!getAccountUsers.data.has_next)
                    break;

                page++;
            }
            return null;
        }

        #endregion

        public SubAccountResponse CreateSubAccount(SubAccountRequest request)
        {
            var logPrefix = $"[{_serviceName}][{nameof(CreateSubAccount)}]";
            _logger?.LogTrace($"{logPrefix} Started");
            var setting = LocalConfig.Instance.GetSettings();
            CreateSubAccountResponse newAcc = null;
            ViaBtcUser user = null;
            try
            {
                if (string.IsNullOrEmpty(request.SubAccountName))
                    throw new ServiceException("SubAccountName Can't be empty!");

                user = CheckUser(setting, request.ApiKey);
                var bbaClient = new BBAClient(setting.BBAGatewayUrl, user.BBASettings.BBAGatewayApiKey, user.BBASettings.BBAGatewaySecret);
                var nftData = GetNftData(bbaClient, request.NftId)?.GetNFTsResult?.nfts?.FirstOrDefault();
                MissingValuesRedefinition(request, nftData);

                var viaBtc = new ViaBtcClient(TokenInfo(user).ViaBtcToken);
                newAcc = CreateOrFindAcc(request, user, viaBtc);

                //_logger?.LogTrace($"{logPrefix} SetUserId");
                SetUser(newAcc.Data.Id, user, viaBtc);

                var addressesRses = SetAllWithdrawAddresses(user, request, viaBtc);

                //try
                //{
                //    var bbaResp = bbaClient.SaveNFT(request.NftId,
                //        user.BBASettings.HarvestDataAccessKey,
                //        user.BBASettings.HarvestDataType,
                //        newAcc.Data.Id.ToString(),
                //        request.MinimalPaymentAmount,
                //        request.SubAccountName,
                //        user.ApiKey,
                //        request.MiningCoinCode)
                //        .GetAwaiter().GetResult();
                //}
                //catch (Exception e)
                //{
                //    throw new ServiceException($"BBA Error! JSON:{e.Message}");
                //}

                string remark = request.SubAccountDescription;
                WatcherData watcher = null;

                var existWatcher = GetExistingWatcher(viaBtc, request.SubAccountName, remark, user);
                if (existWatcher != null)
                {
                    _logger?.LogTrace($"{logPrefix} Watcher already exist : {existWatcher.url}");
                    watcher = existWatcher;
                }
                else
                {
                    Thread.Sleep(30 * 1000);
                    CreateWatcherResponse watcherResp = MakeApiCallWithCheck(user, () => viaBtc.CreateWatcher(new CreateWatcherRequest
                    {
                        user_id = newAcc.Data.Id,
                        open_auth = "[\"dashboard\",\"worker\",\"profit\",\"asset\"]",
                        verify_code = GuardService.ComputeCode(user.GuardSecretKey),
                        verify_type = "google_code",
                        remark = remark
                    }));
                    _logger?.LogTrace($"{logPrefix} CreatedWatcher : {watcherResp.data.url}, Code: {watcherResp.Code} {watcherResp.Message}");
                    watcher = watcherResp.data;
                }

                SaveHarvestData(bbaClient, request, newAcc.Data.Id.ToString(), user, watcher?.access_key, nftData?.harvestList);

                var warnMsg = string.Join("; ", addressesRses.Where(x => !string.IsNullOrWhiteSpace(x.Message)).Select(x => $"Coin: {x.Coin} > {x.Message}"));

                return new SubAccountResponse
                {
                    SubAccountId = newAcc.Data.Id,
                    Message = string.IsNullOrWhiteSpace(warnMsg) ? "Success!" : warnMsg,
                    WatcherLink = watcher?.url
                };
            }
            catch (ServiceException exc)
            {
                _logger?.LogError($"{logPrefix} - {exc.Message}. UserId - [{newAcc?.Data?.Id ?? 0}]", exc);
                return new SubAccountResponse { Error = exc.Message, SubAccountId = newAcc?.Data?.Id ?? 0 };
            }
            catch (Exception exc)
            {
                var id = Guid.NewGuid().ToString();
                _logger?.LogError($"{logPrefix} Error[{id}] - {exc.Message}. UserId - [{newAcc?.Data?.Id ?? 0}]", exc);
                return new SubAccountResponse { Error = $"Internal Server Error. Error ID - {id}" };
            }
            finally
            {
                try
                {
                    LocalConfig.Instance.Save();
                }
                catch (Exception ex)
                {
                    var id = Guid.NewGuid().ToString();
                    _logger?.LogError($"{logPrefix} Error[{id}] - {ex.Message}. UserId - [{newAcc?.Data?.Id ?? 0}]", ex);
                }
                if (user != null) user.IsBusy = false;
                _logger?.LogTrace($"{logPrefix} Ended");
            }
        }

        private void SetUser(int neededUser, ViaBtcUser user, ViaBtcClient viaBtc)
        {
            var setUserId = MakeApiCallWithCheck(user, () => viaBtc.SetUserId(new SetUserIdRequest { id = neededUser }));

            var getUserInfo = MakeApiCallWithCheck(user, () => viaBtc.GetUserInfo());
            if (getUserInfo.Data.id != neededUser)
            {
                setUserId = MakeApiCallWithCheck(user, () => viaBtc.SetUserId(new SetUserIdRequest { id = neededUser }));

                getUserInfo = MakeApiCallWithCheck(user, () => viaBtc.GetUserInfo());
                if (getUserInfo.Data.id != neededUser) throw new ServiceException($"Can't change userID on website! Please repeat [CreateSubAccount] later with userId: [{neededUser}]");
            }
        }

        public override string UpdateWithdrawalAddress(ViaBtcUser user, NFTHarvestData harvest, List<WithdrawAddress> withdrawAddresses)
        {
            var viaBtc = new ViaBtcClient(TokenInfo(user).ViaBtcToken);
            if (!int.TryParse(harvest.userID, out var neededUserId))
                throw new ServiceException($"Can't parse userId in harvest data!");
            SetUser(neededUserId, user, viaBtc);
            var request = new SubAccountRequest
            {
                SubAccountName = harvest.accountName,
                MiningCoinCode = harvest.coinCode,
                MinimalPaymentAmount = harvest.minimalPaymentAmount,
                WithdrawAddresses = withdrawAddresses
            };
            var addressesRses = SetAllWithdrawAddresses(user, request, viaBtc);
            var warnMsg = string.Join("; ", addressesRses.Where(x => !string.IsNullOrWhiteSpace(x.Message)).Select(x => $"Coin: {x.Coin} > {x.Message}"));
            return string.IsNullOrWhiteSpace(warnMsg) ? "ok" : warnMsg;
        }

        protected override void FillHarvest(SubAccountRequest request, string userId, ViaBtcUser user, string accessKey, NFTHarvestData harvest)
        {
            harvest.accessKey = accessKey;
            harvest.type = CurrentPoolType();
            harvest.userID = userId;
            harvest.minimalPaymentAmount = request.MinimalPaymentAmount;
            harvest.accountName = request.SubAccountName;
            harvest.apiKey = user.ApiKey;
            harvest.coinCode = request.MiningCoinCode;
        }

        private CreateSubAccountResponse CreateOrFindAcc(SubAccountRequest request, ViaBtcUser user, ViaBtcClient viaBtc)
        {
            var logPrefix = $"[{_serviceName}][{nameof(CreateOrFindAcc)}]";
            CreateSubAccountResponse newAcc;
            if (request.SubAccountId == 0)
            {
                _logger?.LogTrace($"{logPrefix} ViaBtc try to find exist Account");
                int existingAccountId = GetExistingAccountId(viaBtc, request.SubAccountName, user);
                if (existingAccountId == 0)
                {
                    newAcc = MakeApiCallWithCheck(user, () => viaBtc.CreateSubAccount(request.SubAccountName));
                    user.ViaBtcSomeAccToPushApis = newAcc.Data.Id;
                }
                else
                    newAcc = new CreateSubAccountResponse
                    {
                        Data = new SubAccount
                        { Account = request.SubAccountName, Id = existingAccountId }
                    };
            }
            else
                newAcc = new CreateSubAccountResponse
                {
                    Data = new SubAccount
                    { Account = request.SubAccountName, Id = request.SubAccountId }
                };
            return newAcc;
        }

        public List<WithdrawAddress> SetAllWithdrawAddresses(ViaBtcUser user, SubAccountRequest request, ViaBtcClient viaBtc)
        {
            var logPrefix = $"[{_serviceName}][{nameof(SetAllWithdrawAddresses)}]";

            var currentAddresses = MakeApiCallWithCheck(user, () => viaBtc.GetAccountWithdrawalSettings());

            var allAddresses = GetWithdrawAddresses(request);
            FixAllAddresses(allAddresses, request);

            var emailService = EmailServiceFactory.CreateEmailService(_logger, EmailConfig(user), () => SaveConfig(user));
            DateTime receivedFrom = DateTime.MinValue;

            foreach (var a in allAddresses)
            {
                var curCoinAddress = currentAddresses?.data?.FirstOrDefault(x => x.coin.ToLower() == a.Coin.ToLower());

                if (curCoinAddress?.address == a.Address)
                    _logger?.LogTrace($"{logPrefix} {a.Coin} already has the required address => {curCoinAddress.address}");
                else
                {
                    bool processed = false;
                    if (DateTime.Now - RequestTimes(user).LastEmailRequestTime < TimeSpan.FromMinutes(10)
                        && RequestTimes(user).LastEmailRequestTime > RequestTimes(user).LastEmailReceiveTime
                        && ReferenceEquals(a, allAddresses.First())) // this case if email recieved too late and it's firt loop
                    {
                        try
                        {
                            receivedFrom = GetEmailAndSetWithdraw(user, viaBtc, emailService, RequestTimes(user).LastEmailRequestTime, a, DateTime.Now + TimeSpan.FromMinutes(1));
                            processed = true;
                        }
                        catch (Exception) { }
                    }
                    if (!processed)
                    {
                        RequestEmailCode(user, viaBtc);
                        receivedFrom = GetReceiveFrom(user, emailService);
                        receivedFrom = GetEmailAndSetWithdraw(user, viaBtc, emailService, receivedFrom, a);
                    }
                }

                if (curCoinAddress?.minimal_payment == a.MinimalPaymentAmount || curCoinAddress.minimal_payment_choices == null || !curCoinAddress.minimal_payment_choices.Any())
                    _logger?.LogTrace($"{logPrefix} {a.Coin} already has the required minimal payment => {curCoinAddress.minimal_payment}");
                else
                {
                    FixSpecificMinAmount(curCoinAddress, a);
                    SetMinimalPayment(user, viaBtc, a);
                }
            }

            // double check
            currentAddresses = MakeApiCallWithCheck(user, () => viaBtc.GetAccountWithdrawalSettings());
            foreach (var a in allAddresses)
            {
                var curCoinAddress = currentAddresses?.data?.FirstOrDefault(x => x.coin.ToLower() == a.Coin.ToLower());

                if (curCoinAddress?.address == a.Address)
                    continue;
                if (!string.IsNullOrEmpty(a.Message))
                    a.Message = $"couldn't set wallet address [{a.Coin}] {a.Address} <> {curCoinAddress?.address}";
            }

            emailService.Disconnect();
            return allAddresses;
        }

        private void FixSpecificMinAmount(AccountWithdrawalSettings curCoinAddress, WithdrawAddress a)
        {
            if (curCoinAddress.minimal_payment_choices.Contains(a.MinimalPaymentAmount))
                return;
            a.MinimalPaymentAmount = curCoinAddress.min_minimal_payment;
        }

        private DateTime GetEmailAndSetWithdraw(ViaBtcUser user, ViaBtcClient viaBtc, IEmailService emailService, DateTime receivedFrom, WithdrawAddress a, DateTime? endTimeForLookingEmail = null)
        {
            var emailCode = GetEmailCode(emailService,
                                                                 user,
                                                                 receivedFrom,
                                                                 "[ViaBTC] Email Verification",
                                                                 /* language=regex */ @"<p>.*?(\d{6}).*?<\/p>",
                                                                 endTimeForLookingEmail);
            RequestTimes(user).LastEmailReceiveTime = receivedFrom = emailService.LastMessageDate;
            SetWithdrawAddress(user, viaBtc, a, emailCode);
            return receivedFrom;
        }

        private void SetMinimalPayment(ViaBtcUser user, ViaBtcClient viaBtc, WithdrawAddress a)
        {
            var logPrefix = $"[{_serviceName}][{nameof(SetMinimalPayment)}]";

            RequestLimiter(() =>
            {
                _logger?.LogTrace($"{logPrefix} {a.Coin} => {a.MinimalPaymentAmount}");
                RequestTimes(user).LastSetPymentRequestTime = DateTime.Now;
                var setMinimalPayment = MakeApiCallWithCheck(user, () => viaBtc.SetMinimalPayment(
                            new SetMinimalPaymentRequest { coin = a.Coin, minimal_payment = a.MinimalPaymentAmount }));
            }, TimeSpan.FromSeconds(5), RequestTimes(user).LastSetPymentRequestTime);
        }

        private void SetWithdrawAddress(ViaBtcUser user, ViaBtcClient viaBtc, WithdrawAddress a, string emailCode)
        {
            var logPrefix = $"[{_serviceName}][{nameof(SetWithdrawAddress)}]";

            _logger?.LogTrace($"{logPrefix} {a.Coin} => {a.Address}");
            var withdrawAddress = MakeApiCallWithCheck(user, () => viaBtc.WithdrawAddress(new WithdrawAddressRequest
            {
                coin = a.Coin,
                withdraw_address = a.Address,
                email_captcha = emailCode,
                verify_code = GuardService.ComputeCode(user.GuardSecretKey)
            }));

            if (withdrawAddress.Message?.StartsWith("Warning") == true)
                a.Message = withdrawAddress.Message;
        }

        private void RequestEmailCode(ViaBtcUser user, ViaBtcClient viaBtc)
        {
            var logPrefix = $"[{_serviceName}][{nameof(RequestEmailCode)}]";
            _logger?.LogTrace($"{logPrefix} requsting the email code");

            RequestLimiter(() =>
            {
                RequestTimes(user).LastEmailRequestTime = DateTime.Now;
                var requestCode = MakeApiCallWithCheck(user, () => viaBtc.RequestEmailCode());
            }, TimeSpan.FromSeconds(70), RequestTimes(user).LastEmailRequestTime);
        }

        public AccountBalanceResponse GetAccountBalanceV2(GetAccountBalanceRequest request)
        {
            var logPrefix = $"[{_serviceName}][{nameof(GetAccountBalanceV2)}]";

            _logger?.LogTrace($"{logPrefix} Started");
            var setting = LocalConfig.Instance.GetSettings();
            ViaBtcUser user = null;
            try
            {
                if (request.SubAccountId <= 0)
                    throw new ServiceException("SubAccountId should be greater that 0!");

                user = CheckUser(setting, request.ApiKey);

                var viaBtc = new ViaBtcClient(TokenInfo(user).ViaBtcToken);

                var setUserId = MakeApiCallWithCheck(user, () => viaBtc.SetUserId(new SetUserIdRequest { id = request.SubAccountId }));

                var getAccountBalance = MakeApiCallWithCheck(user, () => viaBtc.GetAccountBalance());

                return new AccountBalanceResponse { Balances = getAccountBalance.Data.Select(x => new AccountBalance { Coin = x.coin, Balance = decimal.Parse(x.account_balance) }).ToList() };
            }
            catch (ServiceException exc)
            {
                _logger?.LogError($"{logPrefix} Service Error - {exc.Message}", exc);
                throw new ApplicationException(exc.Message);
            }
            catch (Exception exc)
            {
                _logger?.LogError($"{logPrefix} Error - {exc.Message}", exc);
                throw new ApplicationException(exc.Message);
            }
            finally
            {
                if (user != null) user.IsBusy = false;
                _logger?.LogTrace($"{logPrefix} Ended");
            }
        }

        public string GetAccountBalance(GetAccountBalanceRequest request)
        {
            var logPrefix = $"[{_serviceName}][{nameof(GetAccountBalance)}]";

            _logger?.LogTrace($"{logPrefix} Started");
            var setting = LocalConfig.Instance.GetSettings();
            ViaBtcUser user = null;
            try
            {
                if (request.SubAccountId <= 0)
                    throw new ServiceException("SubAccountId should be greater that 0!");

                user = CheckUser(setting, request.ApiKey);

                var viaBtc = new ViaBtcClient(TokenInfo(user).ViaBtcToken);

                var setUserId = MakeApiCallWithCheck(user, () => viaBtc.SetUserId(new SetUserIdRequest { id = request.SubAccountId }));

                var getAccountBalance = MakeApiCallWithCheck(user, () => viaBtc.GetAccountBalance());

                var amount = getAccountBalance.Data.FirstOrDefault(c => string.Equals(c.coin, request.CoinCode, StringComparison.OrdinalIgnoreCase));
                if (amount != null)
                    return $"{amount.account_balance}";

                return $"[{request.CoinCode}] coin not found!";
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

        public string UpdateMinimalPayment(UpdateMinimalPaymentRequest request)
        {
            var logPrefix = $"[{_serviceName}][{nameof(UpdateMinimalPayment)}]";

            _logger?.LogTrace($"{logPrefix} Started");
            var setting = LocalConfig.Instance.GetSettings();
            ViaBtcUser user = null;
            try
            {
                if (request.SubAccountId <= 0)
                    throw new ServiceException("SubAccountId should be greater that 0!");

                user = CheckUser(setting, request.ApiKey);

                var viaBtc = new ViaBtcClient(TokenInfo(user).ViaBtcToken);

                var setUserId = MakeApiCallWithCheck(user, () => viaBtc.SetUserId(new SetUserIdRequest { id = request.SubAccountId }));

                var setMinimalPayment = MakeApiCallWithCheck(user, () => viaBtc.SetMinimalPayment(
                                          new SetMinimalPaymentRequest { minimal_payment = request.MinimalPaymentAmount, coin = request.Coin ?? "BTC" }));

                return SerializerService.SerializeJson(setMinimalPayment);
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

        protected override EmailConfig EmailConfig(ViaBtcUser user) => user.EmailConfig;

        protected override ViaBtcTokenInfo TokenInfo(ViaBtcUser user) => user.ViaBtcTokenInfo;

        protected override RequestTimes RequestTimes(ViaBtcUser user) => user.ViaBtcRequestTimes;

        protected override string CheckEmailsFrom(ViaBtcUser user) => user.CheckEmailsFrom;

        protected override eNFTHarvestDataType CurrentPoolType() => eNFTHarvestDataType.viaBTC;
    }
}
