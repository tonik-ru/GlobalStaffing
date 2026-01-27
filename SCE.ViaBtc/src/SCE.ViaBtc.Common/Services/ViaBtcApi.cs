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
                var errors = "";
                var orderedPools = new List<KeyValuePair<PoolType, IViaBtcContractService>> { new KeyValuePair<PoolType, IViaBtcContractService>(PoolType.Miningcore, _poolApis[PoolType.Miningcore]) };
                orderedPools.AddRange(_poolApis.Where(x => x.Key != PoolType.Miningcore));
                foreach (var item in orderedPools)
                {
                    var harvest = harvestList.FirstOrDefault(x =>
                        Enum.TryParse<PoolType>(x.type.ToString(), true, out var parsedType)
                        && parsedType == item.Key);
                    if (harvest == null)
                        continue;
                    try
                    {
                        var poolRes = ((BaseApi)item.Value).UpdateWithdrawalAddress(user, harvest, request.WithdrawAddresses);
                        if (poolRes != "ok")
                            errors += $"{item.Key} API update withdraw address warning: {poolRes}\n";
                        else
                            res += $"{item.Key} API update withdraw address result: {poolRes}\n";
                    }
                    catch (NotImplementedException)
                    {
                        errors += $"{item.Key} API does not support updating withdraw address.\n";
                    }
                    catch (Exception ex)
                    {
                        errors += $"{item.Key} API update withdraw address failed: {ex.Message}\n";
                    }
                }
                if (!string.IsNullOrEmpty(errors))
                    return $"Errors: {errors}";
                return res;
            });
        }
    }
}
