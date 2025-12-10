using SCE.ViaBtc.Common.Interfaces;
using SCE.ViaBtc.Common.Models;
using SCE.ViaBtc.Common.Models.Emcd;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Services
{
    public class EmcdApi : BaseApi, IViaBtcContractService
    {
        public EmcdApi() : base("EmcdApi")
        {
        }

        public SubAccountResponse CreateSubAccount(SubAccountRequest request)
        {
            //throw new NotImplementedException();
            LogTraceWithPrefix("Started");
            var setting = LocalConfig.Instance.GetSettings();
            SubuserItem newAcc = null;
            ViaBtcUser user = null;
            try
            {
                if (string.IsNullOrEmpty(request.SubAccountName) && request.SubAccountId <= 0)
                    throw new ServiceException("SubAccountName shoulbe provided or at least SubAccountId should be greater than 0!");

                user = CheckUser(setting, request.ApiKey);

                var bbaClient = new BBAClient(setting.BBAGatewayUrl, user.BBASettings.BBAGatewayApiKey, user.BBASettings.BBAGatewaySecret);
                var nftData = GetNftData(bbaClient, request.NftId)?.GetNFTsResult?.nfts?.FirstOrDefault();
                MissingValuesRedefinition(request, nftData);

                var tokenInfo = TokenInfo(user);
                var emcd = new EmcdClient(tokenInfo.ViaBtcToken, tokenInfo.UserAgent);
                if (!string.IsNullOrEmpty(tokenInfo.RefreshToken))
                {
                    var refreshedToken = MakeApiCallWithCheck(user, () => emcd.RefreshToken(tokenInfo.ViaBtcToken, tokenInfo.RefreshToken));
                    tokenInfo.RefreshToken = refreshedToken.refresh_token;
                    tokenInfo.ViaBtcToken = refreshedToken.access_token;
                    SaveConfig(user);
                }
                newAcc = CreateOrFindAcc(request, user, emcd);

                var addressesRses = SetAllWithdrawAddresses(user, newAcc, request, emcd);

                var curApi = MakeApiCallWithCheck(user, () => emcd.GetApiKey(newAcc.id));
                if (string.IsNullOrEmpty(curApi?.key))
                    curApi = MakeApiCallWithCheck(user, () => emcd.GenerateApiKey(newAcc.id));
                else
                    LogTraceWithPrefix($"Api key already exist : {curApi.key}");
                if (string.IsNullOrEmpty(curApi?.key))
                    throw new ServiceException($"Can't create api key for {newAcc.username} user");
                else
                    LogTraceWithPrefix($"[CreatedApi] : {curApi.key}");

                var watcherUrl = $"https://emcd.io/pool/watcher/en/{curApi.key}";

                SaveHarvestData(bbaClient, request, newAcc.username, user, curApi.key, nftData?.harvestList);

                var warnMsg = string.Join("; ", addressesRses.Where(x => !string.IsNullOrWhiteSpace(x.Message)).Select(x => $"Coin: {x.Coin} > {x.Message}"));

                return new SubAccountResponse
                {
                    SubAccountId = newAcc.old_id,
                    Message = string.IsNullOrWhiteSpace(warnMsg) ? "Success!" : warnMsg,
                    WatcherLink = watcherUrl,
                    UserId = newAcc.username
                };
            }
            catch (ServiceException exc)
            {
                LogErrorWithPrefix($"- {exc.Message}. UserId - [{newAcc?.id}] ({newAcc?.old_id ?? 0})", exc);
                return new SubAccountResponse { Error = exc.Message, SubAccountId = newAcc?.old_id ?? 0, UserId = newAcc?.id };
            }
            catch (Exception exc)
            {
                var id = Guid.NewGuid().ToString();
                LogErrorWithPrefix($"Error[{id}] - {exc.Message}. UserId - [{newAcc?.id}] ({newAcc?.old_id ?? 0})", exc);
                return new SubAccountResponse { Error = $"Internal Server Error. Error ID - {id}" };
            }
            finally
            {
                SaveConfig(user);
                if (user != null) user.IsBusy = false;
                LogTraceWithPrefix("Ended");
            }
        }

        private List<WithdrawAddress> SetAllWithdrawAddresses(ViaBtcUser user, SubuserItem newAcc, SubAccountRequest request, EmcdClient emcd)
        {
            var allAddresses = GetWithdrawAddresses(request);
            FixAllAddresses(allAddresses, request);

            var emailService = EmailServiceFactory.CreateEmailService(_logger, EmailConfig(user), () => SaveConfig(user));
            PersonalAddressResponse personalAddressResponse = null;
            var conf = MakeApiCallWithCheck(user, () => emcd.GetConfig());

            foreach (var a in allAddresses)
            {
                var receivedFrom = GetReceiveFrom(user, emailService);
                var coin = a.Coin.ToLower();
                var networkConf = conf.coins.FirstOrDefault(x => string.Equals(x.title, coin, StringComparison.InvariantCultureIgnoreCase))?.networks?.FirstOrDefault();
                if (networkConf == null)
                {
                    LogTraceWithPrefix($"Unsupported coin could not be setted. Coin: {coin}");
                    continue;
                }

                //if (!networkConf.is_free_withdraw)
                //{
                //    a.Message = "This coin cannot be withdrawn automatically";
                //    LogTraceWithPrefix($"This coin cannot be withdrawn automatically. Coin: {coin}");
                //    continue;
                //}

                var minPaymentAmount = Convert.ToDecimal(a.MinimalPaymentAmount);
                if (minPaymentAmount < networkConf.minpay_mining)
                    minPaymentAmount = networkConf.minpay_mining;
                var personalAddr = MakeApiCallWithCheck(user, () => emcd.GetPersonalAddress(newAcc.old_id, networkConf.network_id))?.addresses?.FirstOrDefault();

                if (personalAddr?.address == a.Address)
                    LogTraceWithPrefix($"{a.Coin} already has the required address => {personalAddr?.address}");
                else
                {
                    personalAddressResponse = SetWithdrawalAddress(user, a.Address, networkConf.network_id, minPaymentAmount, newAcc.old_id, receivedFrom, emcd, emailService);
                    CheckWithdrayChanges(newAcc, a, minPaymentAmount, personalAddressResponse);
                    continue;
                }

                if (minPaymentAmount == personalAddr.min_payout)
                {
                    LogTraceWithPrefix($"{a.Coin} already has the required address => {personalAddr?.address}");
                    continue;
                }

                personalAddressResponse = MakeApiCallWithCheck(user, () => emcd.MinorUpdatePersonalAddress(new MinorUpdatePersonalAddressRequest
                {
                    old_id = newAcc.old_id,
                    is_disabled = false,
                    min_payout = minPaymentAmount,
                    network = networkConf.network_id
                }));
                CheckWithdrayChanges(newAcc, a, minPaymentAmount, personalAddressResponse);
            }
            return allAddresses;
        }

        private static void CheckWithdrayChanges(SubuserItem newAcc, WithdrawAddress a, decimal minPaymentAmount, PersonalAddressResponse validareResponse)
        {
            if (!string.Equals(a.Address, validareResponse.address, StringComparison.InvariantCultureIgnoreCase))
                throw new ServiceException($"Wrong address was saved. {validareResponse.address} istead of {a.Address}");
            if (minPaymentAmount != validareResponse.min_payout)
                throw new ServiceException($"Wrong miniman payout was saved. {validareResponse.min_payout} istead of {minPaymentAmount}");
            if (!string.Equals(newAcc.id, validareResponse.user_uuid, StringComparison.InvariantCultureIgnoreCase))
                throw new ServiceException($"Wrong subuser was modified. {validareResponse.user_uuid} istead of {newAcc.id}");
        }

        private PersonalAddressResponse SetWithdrawalAddress(ViaBtcUser user, string address, string network, decimal minPaymentAmount, int oldId, DateTime receivedFrom, EmcdClient emcd, IEmailService emailService)
        {
            var personalResp = MakeApiCallWithCheck(user, () => emcd.CreatePersonalAddress(new CreatePersonalAddressRequest
            {
                old_id = oldId,
                address = address,
                min_payout = minPaymentAmount,
                network = network
            }));

            if (string.IsNullOrEmpty(personalResp.secret_key))
                throw new ServiceException("Can't get secret key to set address!");

            RequestTimes(user).LastEmailRequestTime = DateTime.Now;
            MakeApiCallWithCheck(user, () => emcd.CreatePersonalAddress(new CreatePersonalAddressRequest
            {
                old_id = oldId,
                address = address,
                min_payout = minPaymentAmount,
                network = network,
                secret_key = personalResp.secret_key,
                secret_value = GuardService.ComputeCode(user.EmcdGuardSecretKey)
            }));

            return ProcessAndValidateEmail(user, emcd, emailService, receivedFrom);
        }

        private PersonalAddressResponse ProcessAndValidateEmail(ViaBtcUser user, EmcdClient emcd, IEmailService emailService, DateTime receivedFrom)
        {
            var emailCode = GetEmailCode(emailService,
                                                             user,
                                                             receivedFrom,
                                                             "Changing the payment address",
                                                             /*language = regex */ $@"mining-account\/changeAddr\/(.*?)""");
            RequestTimes(user).LastEmailReceiveTime = receivedFrom = emailService.LastMessageDate;
            return MakeApiCallWithCheck(user, () => emcd.EmailValidate(emailCode));
        }

        private string AdjustName(string name)
        {
            name = name.Replace("-", "_");
            Regex regex = new Regex(@"^[a-zA-Z\d_\.]+$");
            if (!regex.IsMatch(name))
                throw new ServiceException("Username can only contain Latin letters, numbers, underscores and dots");
            return name;
        }

        private SubuserItem CreateOrFindAcc(SubAccountRequest request, ViaBtcUser user, EmcdClient emcd)
        {
            SubuserItem newAcc;
            LogTraceWithPrefix("try to find exist Account");

            var existUsers = MakeApiCallWithCheck(user, () => emcd.GetSubusers());
            if (request.SubAccountId != 0)
            {
                newAcc = existUsers.subusers?.FirstOrDefault(x => x.old_id == request.SubAccountId);
                if (newAcc == null)
                    throw new ServiceException($"Can't find user with {request.SubAccountId} old_id (SubAccountId)");
                if (!string.IsNullOrEmpty(request.SubAccountName) && !string.Equals(request.SubAccountName, newAcc.username, StringComparison.InvariantCultureIgnoreCase))
                    throw new ServiceException($"SubAccountName is not the same with provided id [{request.SubAccountId}] old_id (SubAccountId), acc name: {newAcc.username}, provided name: {request.SubAccountName}");
                return newAcc;
            }

            var subAccountName = AdjustName(request.SubAccountName);
            newAcc = existUsers.subusers?.FirstOrDefault(x => string.Equals(x.username, subAccountName, StringComparison.InvariantCultureIgnoreCase));

            if (newAcc != null)
                return newAcc;

            MakeApiCallWithCheck(user, () => emcd.CreateSubAccount(request.SubAccountName));
            existUsers = MakeApiCallWithCheck(user, () => emcd.GetSubusers());
            newAcc = existUsers.subusers?.FirstOrDefault(x => string.Equals(x.username, subAccountName, StringComparison.InvariantCultureIgnoreCase));
            if (newAcc == null)
                throw new ServiceException("Can't create Sub Account!");

            return newAcc;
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
            BaseResponse response = (BaseResponse)resp;

            if (response?.message == "access token expired")
                TokenInfo(user).ViaBtcTokenIsActive = false;

            if (!string.IsNullOrEmpty(response?.message) && !_acceptedMessages.Contains(response?.message))
                throw new ServiceException(
                    $"Error with {methodName}! Message [{response.message}]");
        }

        protected override EmailConfig EmailConfig(ViaBtcUser user) => user.EmcdEmailConfig;

        protected override string CheckEmailsFrom(ViaBtcUser user) => user.EmcdCheckEmailsFrom;

        protected override eNFTHarvestDataType CurrentPoolType() => eNFTHarvestDataType.emcd;

        protected override void FillHarvest(SubAccountRequest request, string userId, ViaBtcUser user, string accessKey, NFTHarvestData harvest)
        {
            harvest.accessKey = accessKey;
            harvest.type = CurrentPoolType();
            harvest.userID = userId;
            harvest.minimalPaymentAmount = request.MinimalPaymentAmount;
            harvest.accountName = AdjustName(request.SubAccountName);
            harvest.apiKey = accessKey;
            harvest.coinCode = request.MiningCoinCode;
        }

        protected override RequestTimes RequestTimes(ViaBtcUser user) => user.EmcdRequestTimes;

        protected override ViaBtcTokenInfo TokenInfo(ViaBtcUser user) => user.EmcdTokenInfo;
    }
}
