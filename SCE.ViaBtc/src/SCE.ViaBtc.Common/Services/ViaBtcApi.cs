#region using

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using SCE.ViaBtc.Common.Interfaces;
using SCE.ViaBtc.Common.Models;
using SCE.ViaBtc.Common.Models.ViaBtc;

#endregion

namespace SCE.ViaBtc.Common.Services
{
    public class ViaBtcApi : IViaBtcContractService
    {
        private readonly ILogger _logger;
        private static object _lockObject = new object();

        public ViaBtcApi()
        {
            _logger = new FileLogger();
        }

        #region Help Methods

        private ViaBtcUser CheckUser(Settings setting, string apiKey)
        {
            if (string.IsNullOrEmpty(apiKey))
                throw new ServiceException("ApiKey can't be empty");

            var user = setting.ViaBtcUsers.Find(i => string.Equals(i.ApiKey, apiKey));
            if (user == null)
                throw new ServiceException("Api key is not valid!");

            return user;
        }

        private void CheckUserBusyThreeTimes(ViaBtcUser user)
        {
            int attempts = 0;

            while (attempts < 3)
            {
                if (!user.IsBusy)
                    break;

                Thread.Sleep(2000);
                attempts++;

                if (attempts == 3)
                    throw new ServiceException("Service is busy. Please come back later");
            }
        }

        private void CheckResponseError(string methodName, BaseResponse response, ViaBtcUser user)
        {
            if (response.Code == 401)
                user.ViaBtcTokenInfo.ViaBtcTokenIsActive = false;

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
            var existingUsers = new List<SCE.ViaBtc.Common.Models.ViaBtc.AccountInfo>();
            while (true)
            {
                var getAccountUsers = viaBtc.GetAccountUsers(page).GetAwaiter().GetResult();
                CheckResponseError("GetAccountUsers", getAccountUsers, user);
                if (getAccountUsers.data == null)
                    break;

                existingUsers.AddRange(getAccountUsers.data.data);
                if (!getAccountUsers.data.has_next)
                    break;

                page++;
            }

            var existingAccount = existingUsers.Find(i => i.account == subAccountName);
            if (existingAccount != null)
                existingAccountId = existingAccount.id;

            return existingAccountId;
        }

        #endregion

        public SubAccountResponse CreateSubAccount(SubAccountRequest request)
        {
            _logger?.LogTrace($"[ViaBtcService][CreateSubAccount] Started");
            var setting = LocalConfig.Instance.GetSettings();
            CreateSubAccountResponse newAcc = null;
            ViaBtcUser user = null;
            try
            {
                if (string.IsNullOrEmpty(request.SubAccountName))
                    throw new ServiceException("SubAccountName Can't be empty!");

                user = CheckUser(setting, request.ApiKey);
                if (!user.ViaBtcTokenInfo.ViaBtcTokenIsActive)
                    throw new ServiceException("Token is not valid. Please come back later");

                lock (_lockObject)
                {
                    CheckUserBusyThreeTimes(user);
                    user.IsBusy = true;
                }

                var viaBtc = new ViaBtcClient(user.ViaBtcTokenInfo.ViaBtcToken);
                var emailService = new EmailService(_logger);
                var bbaClient = new BBAClient(setting.BBAGatewayUrl, user.BBASettings.BBAGatewayApiKey, user.BBASettings.BBAGatewaySecret);

                _logger?.LogTrace($"[ViaBtcService][CreateSubAccount] ViaBtc CreateSubAccount");

                if (request.SubAccountId == 0)
                {
                    int existingAccountId = GetExistingAccountId(viaBtc, request.SubAccountName, user);
                    if (existingAccountId == 0)
                    {
                        newAcc = viaBtc.CreateSubAccount(request.SubAccountName).GetAwaiter().GetResult();
                        CheckResponseError("CreateSubAccount", newAcc, user);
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

                _logger?.LogTrace($"[ViaBtcService][CreateSubAccount] SetUserId");
                var setUserId = viaBtc.SetUserId(new SetUserIdRequest { id = newAcc.Data.Id }).GetAwaiter().GetResult();
                CheckResponseError("SetUserId", setUserId, user);

                _logger?.LogTrace($"[ViaBtcService][CreateSubAccount] Get Additional User Info");

                var getUserInfo = viaBtc.GetUserInfo().GetAwaiter().GetResult();
                CheckResponseError("GetUserInfo", getUserInfo, user);
                if (getUserInfo.Data.id != newAcc.Data.Id)
                {
                    setUserId = viaBtc.SetUserId(new SetUserIdRequest { id = newAcc.Data.Id }).GetAwaiter().GetResult();
                    CheckResponseError("SetUserId", setUserId, user);

                    getUserInfo = viaBtc.GetUserInfo().GetAwaiter().GetResult();
                    CheckResponseError("GetUserInfo", getUserInfo, user);
                    if (getUserInfo.Data.id != newAcc.Data.Id) throw new ServiceException($"Can't change userID on website! Please repeat [CreateSubAccount] later with userId: [{newAcc.Data.Id}]");
                }

                _logger?.LogTrace($"[ViaBtcService][CreateSubAccount] RequestEmailCode");
                var requestCode = viaBtc.RequestEmailCode().GetAwaiter().GetResult();
                CheckResponseError("RequestEmailCode", requestCode, user);

                // waiting for email
                Thread.Sleep(30 * 1000);
                _logger?.LogTrace($"[ViaBtcService][CreateSubAccount] GetEmailCode");
                var emailCode = emailService.GetEmailCode(user.EmailConfig, DateTime.Today, DateTime.Now, user.CheckEmailsFrom);
                if (!string.IsNullOrEmpty(emailCode))
                {
                    SetAllWithdrawAddresses(user, request);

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
                }
                else
                {
                    _logger?.LogTrace($"[ViaBtcService][CreateSubAccount] email code not found");
                    throw new ServiceException("Email Code not found!");
                }

                Thread.Sleep(30 * 1000);
                _logger?.LogTrace($"[ViaBtcService][CreateSubAccount][CreateWatcher] UserId: {newAcc.Data.Id}");
                string remark = request.SubAccountDescription ?? $"{newAcc.Data.Account}";
                var watcher = viaBtc.CreateWatcher(new CreateWatcherRequest
                {
                    user_id = newAcc.Data.Id,
                    open_auth = "[\"dashboard\",\"worker\",\"profit\",\"asset\"]",
                    verify_code = GuardService.ComputeCode(user.GuardSecretKey),
                    verify_type = "google_code",
                    remark = remark
                }).GetAwaiter().GetResult();

                _logger?.LogTrace($"[ViaBtcService][CreateSubAccount][CreatedWatcher] : {watcher.data.url}, Code: {watcher.Code} {watcher.Message}");

                return new SubAccountResponse
                {
                    SubAccountId = newAcc.Data.Id,
                    Message = "Success!",
                    WatcherLink = watcher.data.url
                };
            }
            catch (ServiceException exc)
            {
                _logger?.LogError($"[ViaBtcService][CreateSubAccount] - {exc.Message}. UserId - [{newAcc?.Data?.Id ?? 0}]", exc);
                return new SubAccountResponse { Error = exc.Message, SubAccountId = newAcc?.Data?.Id ?? 0 };
            }
            catch (Exception exc)
            {
                var id = Guid.NewGuid().ToString();
                _logger?.LogError($"[ViaBtcService][CreateSubAccount] Error[{id}] - {exc.Message}. UserId - [{newAcc?.Data?.Id ?? 0}]", exc);
                return new SubAccountResponse { Error = $"Internal Server Error. Error ID - {id}" };
            }
            finally
            {
                if (user != null) user.IsBusy = false;
                _logger?.LogTrace($"[ViaBtcService][CreateSubAccount] Ended");
            }
        }

        public void SetAllWithdrawAddresses(ViaBtcUser user, SubAccountRequest request)
        {
            var setting = LocalConfig.Instance.GetSettings();
            var viaBtc = new ViaBtcClient(user.ViaBtcTokenInfo.ViaBtcToken);
            var emailService = new EmailService(_logger);

            var allAddresses = new List<WithdrawAddress>();
            if (request.WithdrawAddresses != null)
                allAddresses = request.WithdrawAddresses;
            else
                allAddresses = new List<WithdrawAddress>() { new WithdrawAddress { Coin = "BTC", Address = request.Wallet, MinimalPaymentAmount = request.MinimalPaymentAmount } };

            foreach (var a in allAddresses)
            {
                _logger?.LogTrace($"[ViaBtcService][CreateSubAccount] RequestEmailCode");
                var requestCode = viaBtc.RequestEmailCode().GetAwaiter().GetResult();
                CheckResponseError("RequestEmailCode", requestCode, user);

                // waiting for email
                Thread.Sleep(30 * 1000);
                _logger?.LogTrace($"[ViaBtcService][CreateSubAccount] GetEmailCode");

                var emailCode = emailService.GetEmailCode(user.EmailConfig, DateTime.Today, DateTime.Now, user.CheckEmailsFrom);
                if (string.IsNullOrEmpty(emailCode))
                {
                    _logger?.LogTrace($"[ViaBtcService][CreateSubAccount] email code not found");
                    throw new ServiceException("Email Code not found!");
                }

                _logger?.LogTrace($"[ViaBtcService][CreateSubAccount] Email Code Found");
                _logger?.LogTrace($"[ViaBtcService][SetWithdrawAddress] {a.Coin} => {a.Address}");
                var withdrawAddress = viaBtc.WithdrawAddress(new WithdrawAddressRequest
                {
                    withdraw_address = request.Wallet,
                    email_captcha = emailCode,
                    verify_code = GuardService.ComputeCode(user.GuardSecretKey)
                }).GetAwaiter().GetResult();
                CheckResponseError("WithdrawAddress", withdrawAddress, user);

                var setMinimalPayment = viaBtc.SetMinimalPayment(
                        new SetMinimalPaymentRequest { coin = a.Coin, minimal_payment = a.MinimalPaymentAmount }).GetAwaiter()
                    .GetResult();
                CheckResponseError("SetMinimalPayment", setMinimalPayment, user);

                if (allAddresses.IndexOf(a) < allAddresses.Count - 1)
                    Thread.Sleep(45 * 1000);
            }
        }
        
        public string UpdateToken(UpdateTokenRequest request)
        {
            ViaBtcUser user = null;
            try
            {
                _logger?.LogTrace($"[ViaBtcService][UpdateToken] Started");
                var setting = LocalConfig.Instance.GetSettings();

                user = CheckUser(setting, request.ApiKey);

                lock (_lockObject)
                {
                    CheckUserBusyThreeTimes(user);
                    user.IsBusy = true;
                }

                user.ViaBtcTokenInfo.ViaBtcToken = request.Token;
                user.ViaBtcTokenInfo.UpdatedDate = DateTime.Now;
                user.ViaBtcTokenInfo.ViaBtcTokenIsActive = true;

                return "Server received the token";
            }
            catch (ServiceException exc)
            {
                return exc.Message;
            }
            catch (Exception exc)
            {
                _logger?.LogError($"[ViaBtcService][UpdateToken] Error - {exc.Message}", exc);
                return exc.Message;
            }
            finally
            {
                if (user != null) user.IsBusy = false;
                _logger?.LogTrace($"[ViaBtcService][UpdateToken] Ended");
            }
        }

        public AccountBalanceResponse GetAccountBalanceV2(GetAccountBalanceRequest request)
        {
            _logger?.LogTrace($"[ViaBtcService][GetAccountBalanceV2] Started");
            var setting = LocalConfig.Instance.GetSettings();
            ViaBtcUser user = null;
            try
            {
                if (request.SubAccountId <= 0)
                    throw new ServiceException("SubAccountId should be greater that 0!");

                user = CheckUser(setting, request.ApiKey);
                if (!user.ViaBtcTokenInfo.ViaBtcTokenIsActive)
                    throw new ServiceException("Token is not valid. Please come back later");

                lock (_lockObject)
                {
                    CheckUserBusyThreeTimes(user);
                    user.IsBusy = true;
                }

                var viaBtc = new ViaBtcClient(user.ViaBtcTokenInfo.ViaBtcToken);

                _logger?.LogTrace($"[ViaBtcService][CreateSubAccount] SetUserId");
                var setUserId = viaBtc.SetUserId(new SetUserIdRequest { id = request.SubAccountId }).GetAwaiter().GetResult();
                CheckResponseError("SetUserId", setUserId, user);

                _logger?.LogTrace($"[ViaBtcService][GetAccountBalanceV2] ViaBtc GetAccountBalance");
                var getAccountBalance = viaBtc.GetAccountBalance().GetAwaiter()
                     .GetResult();
                CheckResponseError("GetAccountBalance", getAccountBalance, user);

                return new AccountBalanceResponse { Balances = getAccountBalance.Data.Select(x => new AccountBalance { Coin = x.coin, Balance = decimal.Parse(x.account_balance) }).ToList() };
            }
            catch (ServiceException exc)
            {
                _logger?.LogError($"[ViaBtcService][GetAccountBalanceV2] Service Error - {exc.Message}", exc);
                throw new ApplicationException(exc.Message);
            }
            catch (Exception exc)
            {
                _logger?.LogError($"[ViaBtcService][GetAccountBalanceV2] Error - {exc.Message}", exc);
                throw new ApplicationException(exc.Message);
            }
            finally
            {
                if (user != null) user.IsBusy = false;
                _logger?.LogTrace($"[ViaBtcService][GetAccountBalanceV2] Ended");
            }
        }

        public string GetAccountBalance(GetAccountBalanceRequest request)
        {
            _logger?.LogTrace($"[ViaBtcService][GetAccountBalance] Started");
            var setting = LocalConfig.Instance.GetSettings();
            ViaBtcUser user = null;
            try
            {
                if (request.SubAccountId <= 0)
                    throw new ServiceException("SubAccountId should be greater that 0!");

                user = CheckUser(setting, request.ApiKey);
                if (!user.ViaBtcTokenInfo.ViaBtcTokenIsActive)
                    throw new ServiceException("Token is not valid. Please come back later");

                lock (_lockObject)
                {
                    CheckUserBusyThreeTimes(user);
                    user.IsBusy = true;
                }

                var viaBtc = new ViaBtcClient(user.ViaBtcTokenInfo.ViaBtcToken);

                _logger?.LogTrace($"[ViaBtcService][CreateSubAccount] SetUserId");
                var setUserId = viaBtc.SetUserId(new SetUserIdRequest { id = request.SubAccountId }).GetAwaiter().GetResult();
                CheckResponseError("SetUserId", setUserId, user);

                _logger?.LogTrace($"[ViaBtcService][GetAccountBalance] ViaBtc GetAccountBalance");
                var getAccountBalance = viaBtc.GetAccountBalance().GetAwaiter()
                     .GetResult();
                CheckResponseError("GetAccountBalance", getAccountBalance, user);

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
                _logger?.LogError($"[ViaBtcService][GetAccountBalance] Error - {exc.Message}", exc);
                return exc.Message;
            }
            finally
            {
                if (user != null) user.IsBusy = false;
                _logger?.LogTrace($"[ViaBtcService][GetAccountBalance] Ended");
            }
        }

        public string UpdateMinimalPayment(UpdateMinimalPaymentRequest request)
        {
            _logger?.LogTrace($"[ViaBtcService][UpdateMinimalPayment] Started");
            var setting = LocalConfig.Instance.GetSettings();
            ViaBtcUser user = null;
            try
            {
                if (request.SubAccountId <= 0)
                    throw new ServiceException("SubAccountId should be greater that 0!");

                user = CheckUser(setting, request.ApiKey);
                if (!user.ViaBtcTokenInfo.ViaBtcTokenIsActive)
                    throw new ServiceException("Token is not valid. Please come back later");

                lock (_lockObject)
                {
                    CheckUserBusyThreeTimes(user);
                    user.IsBusy = true;
                }

                var viaBtc = new ViaBtcClient(user.ViaBtcTokenInfo.ViaBtcToken);

                _logger?.LogTrace($"[ViaBtcService][UpdateMinimalPayment] SetUserId");
                var setUserId = viaBtc.SetUserId(new SetUserIdRequest { id = request.SubAccountId }).GetAwaiter().GetResult();
                CheckResponseError("SetUserId", setUserId, user);

                _logger?.LogTrace($"[ViaBtcService][UpdateMinimalPayment] SetMinimalPayment");
                var setMinimalPayment = viaBtc.SetMinimalPayment(
                                          new SetMinimalPaymentRequest { minimal_payment = request.MinimalPaymentAmount }).GetAwaiter()
                                      .GetResult();
                CheckResponseError("SetMinimalPayment", setMinimalPayment, user);

                return SerializerService.SerializeJson(setMinimalPayment);
            }
            catch (ServiceException exc)
            {
                return exc.Message;
            }
            catch (Exception exc)
            {
                _logger?.LogError($"[ViaBtcService][UpdateMinimalPayment] Error - {exc.Message}", exc);
                return exc.Message;
            }
            finally
            {
                if (user != null) user.IsBusy = false;
                _logger?.LogTrace($"[ViaBtcService][UpdateMinimalPayment] Ended");
            }
        }
    }
}
