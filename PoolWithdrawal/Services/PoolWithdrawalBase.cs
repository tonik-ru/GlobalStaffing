using GlobalStaffing;
using GlobalStaffingCrypto;
using GlobalStaffingCrypto.BlockchainAccess.Ethereum;
using GlobalStaffingCrypto.BlockchainAccess;
using PoolWithdrawal.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Security.Policy;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PoolWithdrawal.Services
{
    internal abstract class PoolWithdrawalBase : IPoolWithdrawal, IDisposable
    {
        protected readonly string _baseUrl;
        protected readonly WebClient _webClient;
        protected int _maxAttempts = 3;
        protected TimeSpan _intervalAttempts = TimeSpan.FromSeconds(5);
        protected static List<CryptoCoin> _coins = null;
        protected static List<string> _kdaChains = null;

        public PoolWithdrawalBase(string baseUrl)
        {
            _baseUrl = baseUrl;
            _webClient = new WebClient { BaseAddress = _baseUrl };
        }

        protected async Task<CryptoCoin> GetCryptoCoin(string coin)
        {
            if (_coins == null)
                _coins = await SessionBasket.AllCoins();
            return _coins.FirstOrDefault(x => string.Equals(coin, x.CoinCode, StringComparison.InvariantCultureIgnoreCase));
        }

        public void Dispose()
        {
            _webClient?.Dispose();
        }

        public abstract Task<PoolWithdrawalData> GetPoolWithdrawalAsync(NFTHarvestData harvestData, DateTime? from = null, DateTime? to = null);

        protected async Task<string> ClientCall(string url)
        {
            return await Retry(() => _webClient.DownloadStringTaskAsync(url));
        }

        protected async Task<T> Retry<T>(Func<Task<T>> func)
        {
            for (int attempt = 1; attempt <= _maxAttempts; attempt++)
            {
                try
                {
                    return await func();
                }
                catch (Exception)
                {
                    if (attempt <= _maxAttempts)
                    Thread.Sleep((int)(_intervalAttempts.TotalMilliseconds/* * attempt*/));
                    else
                        throw;
                }
            }
            return default;
        }

        protected IEnumerable<PoolWithdrawalItem> GetSortedAndRanged(IEnumerable<PoolWithdrawalItem> items, DateTime? from = null, DateTime? to = null)
        {
            if (items.Any(x => string.IsNullOrWhiteSpace(x.TxId)))
                return new List<PoolWithdrawalItem>();
            if (from != null || to != null)
                items = items.Where(x => (from == null || x.Date >= from) && (to == null || x.Date <= to));
            return items.OrderByDescending(x => x.Date);
        }

        protected string GenerateRequestErrorMsg(string reqUrl, string respJson)
        {
            return $"Error in response!\r\nRequest url: {_baseUrl}{reqUrl}\r\nRespose JSON: {respJson}";
        }

        protected async Task FillWithBlockchain(List<PoolWithdrawalItem> items)
        {
            foreach (var item in items)
            {
                var cryptoCoin = await GetCryptoCoin(item.Coin);
                if (cryptoCoin == null) continue;
                var txId = item.TxId;
                var st = ExecutionTimeLogger.Start();
                var transDetails = await Retry(() => GetTransactionDetailsAsync(txId, cryptoCoin));
                await ExecutionTimeLogger.Stop($"PoolWithdrawalBase.FillWithBlockchain {item.Coin} {item.TxId}", st).ConfigureAwait(false);
                if (transDetails == null) continue;
                item.Confirmations = (long)transDetails.Confirmations;
                item.FromAddress = transDetails.From;
            }
        }

        private async Task<List<string>> GetKDAChains()
        {
            if (_kdaChains != null) return _kdaChains;
            var accessor = BlockchainAccessorFactory.GetKadenaAccessor(null);
            await accessor.InitClient(false);
            var kdaChains = accessor.GetChainVariants();
            if (kdaChains != null && kdaChains.Any())
            {
                _kdaChains = kdaChains;
            }
            else
            {
                _kdaChains = Enumerable.Range(0, 20)
                               .Select(num => num.ToString())
                               .ToList();
            }
            return _kdaChains;
        }

        protected async Task<BlockchainDetail> GetTransactionDetailsAsync(string txId, CryptoCoin cryptoCoin)
        {
            BlockchainDetail transDetails = null;
            if (cryptoCoin.CoinCode == "KDA")
            {
                if (txId.IndexOf(":") >= 0)
                    return await Crypto.GetTransactionDetailsAsync(txId, cryptoCoin);

                foreach (var chain in await GetKDAChains())
                {
                    transDetails = await Crypto.GetTransactionDetailsAsync($"{txId}:{chain}", cryptoCoin);
                    if (transDetails != null) break;
                }
            }
            else
                transDetails = await Crypto.GetTransactionDetailsAsync(txId, cryptoCoin);
            return transDetails;
        }

        protected async Task<PoolWithdrawalData> ComposeResult(NFTHarvestData harvestData, DateTime? from, DateTime? to, List<PoolWithdrawalItem> totalResult)
        {
            var res = GetSortedAndRanged(totalResult, from, to).ToList();
            await FillWithBlockchain(res);
            return new PoolWithdrawalData { PoolType = harvestData.type, WithdrawalItems = res };
        }
    }
}
