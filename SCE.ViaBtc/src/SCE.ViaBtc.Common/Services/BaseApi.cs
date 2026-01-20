using Newtonsoft.Json;
using SCE.ViaBtc.Common.Interfaces;
using SCE.ViaBtc.Common.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Services
{
    abstract public class BaseApi
    {
        protected readonly ILogger _logger;
        private static readonly object _lockObject = new object();
        protected readonly string _serviceName;

        public BaseApi(string serviceName)
        {
            _logger = new FileLogger();
            _serviceName = serviceName;
        }

        protected void LogTraceWithPrefix(string message, [CallerMemberName] string methodName = "")
        {
            _logger?.LogTrace($"[{_serviceName}][{methodName}] {message}");
        }

        protected void LogErrorWithPrefix(string message, Exception ex, [CallerMemberName] string methodName = "")
        {
            _logger?.LogError($"[{_serviceName}][{methodName}] {message}", ex);
        }

        protected ViaBtcUser CheckUser(Settings setting, string apiKey, bool skipTokenCheck = false)
        {
            if (string.IsNullOrEmpty(apiKey))
                throw new ServiceException("ApiKey can't be empty");

            var user = setting.ViaBtcUsers.Find(i => string.Equals(i.ApiKey, apiKey));
            if (user == null)
                throw new ServiceException("Api key is not valid!");

            if (skipTokenCheck || !TokenInfo(user).ViaBtcTokenIsActive)
                throw new ServiceException("Token is not valid. Please come back later") { IsNotValidTokenException = true };

            lock (_lockObject)
            {
                CheckUserBusyThreeTimes(user);
                user.IsBusy = true;
            }

            return user;
        }

        protected void CheckUserBusyThreeTimes(ViaBtcUser user)
        {
            int attempts = 0;

            while (attempts < 3)
            {
                if (!user.IsBusy)
                    break;

                Thread.Sleep(2000);
                attempts++;

                if (attempts == 3)
                    throw new ServiceException("Service is busy. Please come back later") { IsBusyException = true };
            }
        }

        protected void RequestLimiter(Action action, TimeSpan minInterval, DateTime lastRequestTime)
        {
            var logPrefix = $"[{_serviceName}][{nameof(RequestLimiter)}]";

            var lastReqInterval = DateTime.Now - lastRequestTime;
            if (lastReqInterval < minInterval)
            {
                var sleepInterval = (minInterval - lastReqInterval).TotalMilliseconds;
                _logger?.LogTrace($"{logPrefix} waiting before next requset: {sleepInterval / 1000} sec");

                Thread.Sleep((int)sleepInterval);
            }
            action?.Invoke();
        }

        private string FormatRequestString(MethodCallExpression methodCall)
        {
            var arguments = new StringBuilder();
            var methodInfo = methodCall.Method;
            var parameterNames = methodInfo.GetParameters().Select(p => p.Name).ToArray();
            for (int i = 0; i < parameterNames.Length; i++)
            {
                var argumentValue = EvaluateExpression(methodCall.Arguments[i]);

                string json = JsonConvert.SerializeObject(argumentValue);
                arguments.Append($"{parameterNames[i]}: {json} ");
            }
            return arguments.ToString();
        }

        static object EvaluateExpression(Expression expression)
        {
            var lambda = Expression.Lambda(expression);
            var compiledLambda = lambda.Compile();
            return compiledLambda.DynamicInvoke();
        }

        protected abstract void CheckResponseError(string methodName, object response, ViaBtcUser user);

        protected virtual TimeSpan GetMinRequestDelay { get; } = TimeSpan.FromSeconds(1);
        private static readonly Dictionary<string, DateTime> _lastRequestTimes = new Dictionary<string, DateTime>();
        private static readonly object _lastRequestTimesLocker = new object();

        protected DateTime GetLastRequestTime(ViaBtcUser user)
        {
            lock (_lastRequestTimesLocker)
            {
                var token = TokenInfo(user);
                _lastRequestTimes.TryGetValue(token.ViaBtcToken, out var time);
                return time;
            }
        }

        protected void SetLastRequestTime(ViaBtcUser user, DateTime time)
        {
            lock (_lastRequestTimesLocker)
            {
                var token = TokenInfo(user);
                _lastRequestTimes[token.ViaBtcToken] = time;
            }
        }

        protected T MakeApiCallWithCheck<T>(ViaBtcUser user, Expression<Func<Task<T>>> apiCall, [System.Runtime.CompilerServices.CallerMemberName] string caller = null) where T : class
        {
            if (apiCall.Body is MethodCallExpression body)
            {
                var methodInfo = body.Method;

                if (methodInfo != null)
                {
                    string methodName = methodInfo.Name;
                    string logMsg = $"[{_serviceName}][{caller}] {{{methodName}}}";
                    _logger?.LogTrace(logMsg);
                    var reqInterval = GetMinRequestDelay - (DateTime.Now - GetLastRequestTime(user));
                    if (reqInterval.TotalMilliseconds > 0)
                    {
                        _logger?.LogTrace(logMsg + $" waiting for {reqInterval} before next request...");
                        Thread.Sleep((int)reqInterval.TotalMilliseconds);
                    }
                    var res = apiCall.Compile().Invoke().GetAwaiter().GetResult();
                    SetLastRequestTime(user, DateTime.Now);
                    try
                    {
                        CheckResponseError(methodName, res, user);
                    }
                    catch (Exception ex)
                    {
                        var reStr = $"Api call [{methodName}] failed, the call details - request: {FormatRequestString(body)}; response: {JsonConvert.SerializeObject(res)}";
                        var editedEx = new ServiceException(ex.Message, new Exception(reStr));
                        _logger?.LogTrace(reStr);
                        throw editedEx;
                    }

                    return res;
                }
            }
            throw new ServiceException($"Error [{_serviceName}][{caller}]: Can't find body at {apiCall}");
        }

        protected void SaveConfig(ViaBtcUser user)
        {
            var logPrefix = $"[{_serviceName}][{nameof(SaveConfig)}]";

            try
            {
                LocalConfig.Instance.Save();
            }
            catch (Exception ex)
            {
                var id = Guid.NewGuid().ToString();
                _logger?.LogError($"{logPrefix} Error[{id}] - {ex.Message}. User - [{user?.Email}]", ex);
            }
        }

        protected DateTime GetLastMailDate(IEmailService emailService)
        {
            var receivedFrom = emailService.GetLastEmailDate();
            var receivedFromString = $"{receivedFrom:yyyy-MM-dd HH:mm:ss.fff}";
            if (receivedFrom == DateTime.MinValue)
            {
                receivedFromString = "not found";
                receivedFrom = DateTime.Today;
            }
            _logger?.LogTrace($"[{_serviceName}][GetLastMailDate] Last email date: {receivedFromString}");
            return receivedFrom;
        }

        protected DateTime GetReceiveFrom(ViaBtcUser user, IEmailService emailService)
        {
            DateTime receivedFrom;
            if (RequestTimes(user).LastEmailReceiveTime > DateTime.MinValue)
            {
                receivedFrom = RequestTimes(user).LastEmailReceiveTime;
                _logger?.LogTrace($"[{_serviceName}][SetAllWithdrawAddresses] Last email receive date: {receivedFrom}");
            }
            else if (RequestTimes(user).LastEmailRequestTime > DateTime.MinValue)
            {
                receivedFrom = RequestTimes(user).LastEmailRequestTime.Date;
                _logger?.LogTrace($"[{_serviceName}][SetAllWithdrawAddresses] Last email request date: {receivedFrom}");
            }
            else
            {
                receivedFrom = GetLastMailDate(emailService);
            }

            if (receivedFrom.AddSeconds(1) > DateTime.Now) Thread.Sleep(1000); // to make sure that the date of the next email will be longer than received by at least one second
            return receivedFrom;
        }

        protected void Retry(Action action, int maxAttempts, TimeSpan interval)
        {
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    action();
                    _logger?.LogTrace($"Retrying completed successfully.");
                    return;
                }
                catch (Exception ex)
                {
                    _logger?.LogTrace($"Attempt {attempt} failed: {ex.Message}");
                    if (attempt < maxAttempts)
                    {
                        _logger?.LogTrace($"Retrying in {interval.TotalSeconds} seconds...");
                        Thread.Sleep(interval);
                    }
                    else
                    {
                        _logger?.LogTrace($"Max attempts reached. Unable to complete action.");
                        throw;
                    }
                }
            }
        }

        protected string GetEmailCode(IEmailService emailService, ViaBtcUser user, DateTime receievedFrom, string subject, string regex, DateTime? endTimeForLookingEmail = null)
        {
            var logPrefix = $"[{_serviceName}][{nameof(GetEmailCode)}]";

            var endTimeForLooking = endTimeForLookingEmail ?? DateTime.Now + TimeSpan.FromMinutes(10); // interval for looking for email
            string emailCode = null;
            int attempt = 1;
            Exception lastException = null;
            while (string.IsNullOrEmpty(emailCode) && DateTime.Now < endTimeForLooking)
            {
                try
                {
                    // waiting for email
                    Thread.Sleep(10 * 1000);
                    _logger?.LogTrace($"{logPrefix} Geting Email Code attempt #{attempt++}");
                    var cancellationTokenSource = new CancellationTokenSource();
                    var task = Task.Run(() =>
                    {
                        return emailService.GetEmailCode(receievedFrom,
                                                          DateTime.Today.AddDays(1),
                                                          CheckEmailsFrom(user).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries),
                                                          subject,
                                                          regex, cancellationTokenSource.Token);
                    });
                    if (!Task.WaitAll(new[] { task }, 60 * 1000, cancellationTokenSource.Token))
                        cancellationTokenSource.Cancel();
                    else
                        emailCode = task.Result;
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    try
                    {
                        emailService.ResetClient();
                    }
                    catch (Exception) { }
                }
            }

            if (string.IsNullOrEmpty(emailCode))
            {
                if (lastException != null)
                {
                    ExceptionDispatchInfo di = ExceptionDispatchInfo.Capture(lastException);
                    di.Throw();
                }
                _logger?.LogTrace($"{logPrefix} email code not found");
                throw new ServiceException("Email Code not found!");
            }
            _logger?.LogTrace($"{logPrefix} Email Code Found");

            return emailCode;
        }

        protected virtual EmailConfig EmailConfig(ViaBtcUser user) { throw new NotImplementedException(); }
        protected abstract ViaBtcTokenInfo TokenInfo(ViaBtcUser user);
        protected abstract RequestTimes RequestTimes(ViaBtcUser user);
        protected virtual string CheckEmailsFrom(ViaBtcUser user) { throw new NotImplementedException(); }

        public string UpdateToken(UpdateTokenRequest request)
        {
            var logPrefix = $"[{_serviceName}][{nameof(UpdateToken)}]";

            ViaBtcUser user = null;
            try
            {
                _logger?.LogTrace($"{logPrefix} Started");
                var setting = LocalConfig.Instance.GetSettings();

                user = CheckUser(setting, request.ApiKey, true);

                ViaBtcTokenInfo token = TokenInfo(user);

                token.ViaBtcToken = request.Token;
                token.UpdatedDate = DateTime.Now;
                token.ViaBtcTokenIsActive = true;
                if (request.RefreshIntervalMinutes >= 0)
                    token.RefreshIntervalMinutes = request.RefreshIntervalMinutes;

                return "Server received the token";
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
                SaveConfig(user);
                if (user != null) user.IsBusy = false;
                _logger?.LogTrace($"{logPrefix} Ended");
            }
        }

        protected List<WithdrawAddress> GetWithdrawAddresses(SubAccountRequest request)
        {
            var allAddresses = new List<WithdrawAddress>();
            if (request.WithdrawAddresses != null)
                allAddresses = request.WithdrawAddresses.GroupBy(x => x.Coin.ToUpper())
                                                        .Select(g => g.First())
                                                        .ToList();
            else
                allAddresses = new List<WithdrawAddress>() { new WithdrawAddress { Coin = "BTC", Address = request.Wallet, MinimalPaymentAmount = request.MinimalPaymentAmount } };
            return allAddresses;
        }

        protected void FixAllAddresses(List<WithdrawAddress> allAddresses, SubAccountRequest request)
        {
            foreach (var item in allAddresses)
            {
                if (string.IsNullOrWhiteSpace(item.MinimalPaymentAmount) || Convert.ToDecimal(item.MinimalPaymentAmount) == 0)
                    item.MinimalPaymentAmount = request.MinimalPaymentAmount;
            }
        }

        protected void MissingValuesRedefinition(SubAccountRequest request, AccountNFT nftData)
        {
            if (string.IsNullOrWhiteSpace(request.MinimalPaymentAmount) || Convert.ToDecimal(request.MinimalPaymentAmount) == 0)
                request.MinimalPaymentAmount = FindNftHarvest(
                    nftData,
                    x => !string.IsNullOrEmpty(x.minimalPaymentAmount) && Convert.ToDecimal(x.minimalPaymentAmount) != 0)?.minimalPaymentAmount;
            if (string.IsNullOrWhiteSpace(request.SubAccountDescription))
                request.SubAccountDescription = nftData?.name;
            if (string.IsNullOrWhiteSpace(request.MiningCoinCode))
                request.MiningCoinCode = FindNftHarvest(nftData, x => !string.IsNullOrEmpty(x.coinCode))?.coinCode;
            if (string.IsNullOrWhiteSpace(request.MiningCoinCode))
                throw new ServiceException("Not provided or can't find MiningCoinCode");
        }

        private NFTHarvestData FindNftHarvest(AccountNFT nftData, Func<NFTHarvestData, bool> func)
        {
            return nftData?.harvestList?.FirstOrDefault(func);
        }

        protected GetNftResponse GetNftData(BBAClient bbaClient, int nftId)
        {
            return MakeBBACall<GetNftResponse>(() =>
            {
                return bbaClient.GetNFT(nftId)
                .GetAwaiter().GetResult();
            });
        }

        protected T MakeBBACall<T>(Func<string> func) where T : BaseBBAResponse
        {
            string jsonStr = null;
            T res;
            try
            {
                jsonStr = func();
                res = Newtonsoft.Json.JsonConvert.DeserializeObject<T>(jsonStr);
                if (!string.IsNullOrWhiteSpace(res.ErrorMessage))
                    throw new ServiceException($"BBA Error! {res.ErrorMessage}");
            }
            catch (Exception ex)
            {
                throw new ServiceException($"BBA Error! Can't deserialize object. JSON: {jsonStr}; Ex: {ex.Message}");
            }
            return res;
        }

        protected abstract eNFTHarvestDataType CurrentPoolType();

        protected NFTHarvestData FindHarvestForCurrentPool(List<NFTHarvestData> harvestList)
        {
            return harvestList?.FirstOrDefault(x => x.type == CurrentPoolType());
        }

        protected void SaveHarvestData(BBAClient bbaClient, SubAccountRequest request, string userId, ViaBtcUser user, string accessKey, List<NFTHarvestData> harvestList)
        {
            var newHarvest = false;
            var harvest = FindHarvestForCurrentPool(harvestList);
            if (harvest == null)
            {
                harvest = new NFTHarvestData();
                newHarvest = true;
            }
            FillHarvest(request, userId, user, accessKey, harvest);

            if (harvestList == null)
                harvestList = new List<NFTHarvestData> { harvest };
            else if (newHarvest)
                harvestList.Add(harvest);

            FixCoinCodes(harvestList, request.MiningCoinCode);
            FixEzilUserID(harvestList);

            MakeBBACall<BaseBBAResponse>(() =>
            {
                return bbaClient.SaveNFT(request.NftId,
                harvestList)
                .GetAwaiter().GetResult();
            });
        }

        private void FixEzilUserID(List<NFTHarvestData> harvestList)
        {
            foreach (var item in harvestList)
            {
                if (item.type == eNFTHarvestDataType.eZil && string.IsNullOrWhiteSpace(item.userID))
                    item.userID = "eZil";
            }
        }

        private void FixCoinCodes(List<NFTHarvestData> harvestList, string currentCoinCode)
        {
            if (string.IsNullOrWhiteSpace(currentCoinCode))
            {
                currentCoinCode = harvestList.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.coinCode))?.coinCode;
            }
            foreach (var item in harvestList)
            {
                item.coinCode = currentCoinCode;
            }
        }

        protected void FixKDAAddress(WithdrawAddress a)
        {
            if (Regex.IsMatch(a.Address, @"k:\w*:\d+"))
                a.Address = a.Address.Substring(0, a.Address.LastIndexOf(':'));
        }

        protected abstract void FillHarvest(SubAccountRequest request, string userId, ViaBtcUser user, string accessKey, NFTHarvestData harvest);

        public virtual void RefreshToken(string apiKey)
        {
            return;
        }

        public virtual string UpdateWithdrawalAddress(ViaBtcUser user, NFTHarvestData harvest, List<WithdrawAddress> withdrawAddresses)
        {
            throw new NotImplementedException();
        }

        public virtual string UpdateWithdrawAddress(UpdateWithdrawAddressRequest request)
        {
            throw new NotImplementedException();
        }

        public string UpdateWithdrawAddressBase(UpdateWithdrawAddressRequest request, Func<ViaBtcUser, List<NFTHarvestData>, string> func)
        {
            LogTraceWithPrefix("Started");
            ViaBtcUser user = null;
            try
            {
                if (request?.WithdrawAddresses == null || !request.WithdrawAddresses.Any())
                    throw new ServiceException($"No addresses in the request!");
                var setting = LocalConfig.Instance.GetSettings();
                user = CheckUser(setting, request.ApiKey);
                var bbaClient = new BBAClient(setting.BBAGatewayUrl, user.BBASettings.BBAGatewayApiKey, user.BBASettings.BBAGatewaySecret);
                var nftData = GetNftData(bbaClient, request.NftId)?.GetNFTsResult?.nfts?.FirstOrDefault();
                if (nftData?.harvestList == null || !nftData.harvestList.Any())
                    throw new ServiceException($"No harvest data found for NftId - [{request.NftId}]");
                return func?.Invoke(user, nftData.harvestList);
            }
            catch (ServiceException exc)
            {
                LogErrorWithPrefix($"- {exc.Message}. NftId - [{request.NftId}]", exc);
                return exc.Message;
            }
            catch (Exception exc)
            {
                var id = Guid.NewGuid().ToString();
                LogErrorWithPrefix($"Error[{id}] - {exc.Message}. NftId - [{request.NftId}]", exc);
                return $"Internal Server Error. Error ID - {id}";
            }
            finally
            {
                if (user != null) user.IsBusy = false;
                LogTraceWithPrefix("End Withdrawal updates");
            }
        }
    }
}
