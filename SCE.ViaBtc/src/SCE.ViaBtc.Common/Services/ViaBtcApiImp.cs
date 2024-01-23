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
            if (!string.Equals(response.Message, "OK"))
                throw new ServiceException(
                    $"Error with {methodName}! Code [{response.Code}]. Message [{response.Message}]");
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

                var viaBtc = new ViaBtcClient(TokenInfo(user).ViaBtcToken);
                //var emailService = new EmailService(_logger);
                var bbaClient = new BBAClient(setting.BBAGatewayUrl, user.BBASettings.BBAGatewayApiKey, user.BBASettings.BBAGatewaySecret);
                newAcc = CreateOrFindAcc(request, user, viaBtc);

                //_logger?.LogTrace($"{logPrefix} SetUserId");
                var setUserId = MakeApiCallWithCheck(user, () => viaBtc.SetUserId(new SetUserIdRequest { id = newAcc.Data.Id }));

                var getUserInfo = MakeApiCallWithCheck(user, () => viaBtc.GetUserInfo());
                if (getUserInfo.Data.id != newAcc.Data.Id)
                {
                    setUserId = MakeApiCallWithCheck(user, () => viaBtc.SetUserId(new SetUserIdRequest { id = newAcc.Data.Id }));

                    getUserInfo = MakeApiCallWithCheck(user, () => viaBtc.GetUserInfo());
                    if (getUserInfo.Data.id != newAcc.Data.Id) throw new ServiceException($"Can't change userID on website! Please repeat [CreateSubAccount] later with userId: [{newAcc.Data.Id}]");
                }

                SetAllWithdrawAddresses(user, request, viaBtc);

                try
                {
                    var bbaResp = bbaClient.SaveNFT(request.NftId,
                        user.BBASettings.HarvestDataAccessKey,
                        user.BBASettings.HarvestDataType,
                        newAcc.Data.Id.ToString(),
                        request.MinimalPaymentAmount,
                        request.SubAccountName,
                        user.ApiKey)
                        .GetAwaiter().GetResult();
                }
                catch (Exception e)
                {
                    throw new ServiceException($"BBA Error! JSON:{e.Message}");
                }

                Thread.Sleep(30 * 1000);
                string remark = request.SubAccountDescription ?? $"{newAcc.Data.Account}";
                var watcher = MakeApiCallWithCheck(user, () => viaBtc.CreateWatcher(new CreateWatcherRequest
                {
                    user_id = newAcc.Data.Id,
                    open_auth = "[\"dashboard\",\"worker\",\"profit\",\"asset\"]",
                    verify_code = GuardService.ComputeCode(user.GuardSecretKey),
                    verify_type = "google_code",
                    remark = remark
                }));

                _logger?.LogTrace($"{logPrefix} CreatedWatcher : {watcher.data.url}, Code: {watcher.Code} {watcher.Message}");

                return new SubAccountResponse
                {
                    SubAccountId = newAcc.Data.Id,
                    Message = "Success!",
                    WatcherLink = watcher.data.url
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

        public void SetAllWithdrawAddresses(ViaBtcUser user, SubAccountRequest request, ViaBtcClient viaBtc)
        {
            var logPrefix = $"[{_serviceName}][{nameof(SetAllWithdrawAddresses)}]";

            var currentAddresses = MakeApiCallWithCheck(user, () => viaBtc.GetAccountWithdrawalSettings());

            var allAddresses = new List<WithdrawAddress>();
            if (request.WithdrawAddresses != null)
                allAddresses = request.WithdrawAddresses;
            else
                allAddresses = new List<WithdrawAddress>() { new WithdrawAddress { Coin = "BTC", Address = request.Wallet, MinimalPaymentAmount = request.MinimalPaymentAmount } };

            var emailService = new EmailService(_logger, EmailConfig(user));
            var receivedFrom = GetReceiveFrom(user, emailService);

            if (receivedFrom.AddSeconds(1) > DateTime.Now) Thread.Sleep(1000); // to make sure that the date of the next email will be longer than received by at least one second

            foreach (var a in allAddresses)
            {
                var curCoinAddress = currentAddresses?.data?.FirstOrDefault(x => x.coin.ToLower() == a.Coin.ToLower());

                if (curCoinAddress?.address == a.Address)
                    _logger?.LogTrace($"{logPrefix} {a.Coin} already has the required address => {curCoinAddress.address}");
                else
                {
                    RequestEmailCode(user, viaBtc);

                    var emailCode = GetEmailCode(emailService,
                                                 user,
                                                 receivedFrom,
                                                 "[ViaBTC] Email Verification",
                                                 /* language=regex */ @"<p>.*?(\d{6}).*?<\/p>");
                    RequestTimes(user).LastEmailReceiveTime = receivedFrom = emailService.LastMessageDate;
                    SetWithdrawAddress(user, viaBtc, a, emailCode);
                }

                if (curCoinAddress?.minimal_payment == a.MinimalPaymentAmount)
                    _logger?.LogTrace($"{logPrefix} {a.Coin} already has the required minimal payment => {curCoinAddress.minimal_payment}");
                else
                    SetMinimalPayment(user, viaBtc, a);
            }
            emailService.Disconnect();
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
    }
}
