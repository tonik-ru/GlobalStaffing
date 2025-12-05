using SCE.ViaBtc.Common.Interfaces;
using SCE.ViaBtc.Common.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Services
{
    public class ViaBtcApi : IViaBtcContractService
    {
        private readonly Dictionary<PoolType, IViaBtcContractService> _poolApis;

        public ViaBtcApi()
        {
            _poolApis = new Dictionary<PoolType, IViaBtcContractService>
            {
                { PoolType.ViaBtc, new ViaBtcApiImp() },
                { PoolType.Antpool, new AntpoolApi() },
                { PoolType.F2Pool, new F2PoolApi() },
                { PoolType.Emcd, new EmcdApi() },
                { PoolType.Miningcore, new MiningcoreApi() }
            };
        }

        private IViaBtcContractService DefineApi(BaseRequest req)
        {
            var poolType = req.PoolType;

            if (req.HarvestPoolType != eNFTHarvestDataType.None
                && Enum.TryParse<PoolType>(req.HarvestPoolType.ToString(), true, out var parsedType))
            {
                poolType = parsedType;
            }

            if (_poolApis.TryGetValue(poolType, out var api))
            {
                return api;
            }

            throw new ServiceException($"Can't define Api Type: {poolType}");
        }

        public SubAccountResponse CreateSubAccount(SubAccountRequest request)
        {
            var api = DefineApi(request);
            return api.CreateSubAccount(request);
        }

        public string GetAccountBalance(GetAccountBalanceRequest request)
        {
            var api = DefineApi(request);
            return api.GetAccountBalance(request);
        }

        public AccountBalanceResponse GetAccountBalanceV2(GetAccountBalanceRequest request)
        {
            var api = DefineApi(request);
            return api.GetAccountBalanceV2(request);
        }

        public string UpdateMinimalPayment(UpdateMinimalPaymentRequest request)
        {
            var api = DefineApi(request);
            return api.UpdateMinimalPayment(request);
        }

        public string UpdateToken(UpdateTokenRequest request)
        {
            var api = DefineApi(request);
            return api.UpdateToken(request);
        }

        public string UpdateWithdrawAddress(UpdateWithdrawAddressRequest request)
        {
            var api = (BaseApi)DefineApi(request);
            return api.UpdateWithdrawAddressBase(request, (user, harvestList) =>
            {
                var res = "";
                foreach (var item in _poolApis)
                {
                    var harvest = harvestList.FirstOrDefault(x =>
                        Enum.TryParse<PoolType>(x.type.ToString(), true, out var parsedType)
                        && parsedType == item.Key);
                    if (harvest == null)
                        continue;
                    try
                    {
                        var poolRes = ((BaseApi)item.Value).UpdateWithdrawalAddress(user, harvest, request.WithdrawAddresses);
                        res += $"{item.Key} API update withdraw address result: {poolRes}\n";
                    }
                    catch (NotImplementedException)
                    {
                        res += $"{item.Key} API does not support updating withdraw address.\n";
                    }
                    catch (Exception ex) 
                    {
                        res += $"{item.Key} API update withdraw address failed: {ex.Message}\n";
                    }
                }
                return res;
            });
        }
    }
}
