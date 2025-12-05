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
        private readonly ViaBtcApiImp _viaBtcAip;
        private readonly AntpoolApi _antpoolAip;
        private readonly F2PoolApi _f2PoolAip;
        private readonly EmcdApi _emcdAip;
        private readonly MiningcoreApi _miningcoreAip;

        public ViaBtcApi()
        {
            _viaBtcAip = new ViaBtcApiImp();
            _antpoolAip = new AntpoolApi();
            _f2PoolAip = new F2PoolApi();
            _emcdAip = new EmcdApi();
            _miningcoreAip = new MiningcoreApi();
        }

        private IViaBtcContractService DefineApi(BaseRequest req)
        {
            var poolType = req.PoolType;
            if (req.HarvestPoolType != eNFTHarvestDataType.None)
                poolType = (PoolType)Enum.Parse(typeof(PoolType), req.HarvestPoolType.ToString());
            if (poolType == PoolType.ViaBtc)
                return _viaBtcAip;
            else if (poolType == PoolType.Antpool)
                return _antpoolAip;
            else if (poolType == PoolType.F2Pool)
                return _f2PoolAip;
            else if (poolType == PoolType.Emcd)
                return _emcdAip;
            else if (poolType == PoolType.Miningcore)
                return _miningcoreAip;
            else
                throw new ServiceException("Can't define Api Type");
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
            var api = DefineApi(request);
            return api.UpdateWithdrawAddress(request);
        }
    }
}
