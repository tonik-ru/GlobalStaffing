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
        protected TimeSpan _intervalAttempts = TimeSpan.FromSeconds(1);
        protected static List<CryptoCoin> _coins = null;
        protected static List<string> _kdaChains = null;
        protected readonly ILogger _logger;

        public PoolWithdrawalBase(string baseUrl, ILogger logger)
        {
            _logger = logger;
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

        protected async Task<string> ClientGetRedirection(string url)
        {
            return await Retry(async () =>
            {
                var request = (HttpWebRequest)WebRequest.Create($"{_baseUrl.TrimEnd('/')}/{url.TrimStart('/')}");
                request.Method = "GET";
                request.AllowAutoRedirect = false;

                using (var response = ((HttpWebResponse)await request.GetResponseAsync()))
                {
                    if (response.StatusCode == HttpStatusCode.Found || response.StatusCode == HttpStatusCode.Redirect)
                    {
                        string location = response.Headers["Location"];
                        return location;
                    }
                    else
                        return null;
                }
            });
        }

        protected async Task<T> Retry<T>(Func<Task<T>> func)
        {
            for (int attempt = 1; attempt <= _maxAttempts; attempt++)
            {
                bool wasException = false;
                try
                {
                    return await func();
                }
                catch (Exception)
                {
                    if (attempt < _maxAttempts)
                        wasException = true; // Thread.Sleep((int)(_intervalAttempts.TotalMilliseconds/* * attempt*/));
                    else
                        throw;
                }
                if (wasException)
                    await Task.Delay(_intervalAttempts);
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
            var tasks = items.Select(async item =>
            {
                var cryptoCoin = await GetCryptoCoin(item.Coin);
                if (cryptoCoin == null) return;
                var txId = item.TxId;
                var st = ExecutionTimeLogger.Start();
                BlockchainDetail transDetails = null;
                try
                {
                    transDetails = await GetTransactionDetailsAsync(txId, cryptoCoin);
                }
                catch (Exception ex)
                {
                    _logger?.Info("PoolWithdrawalBase.FillWithBlockchain", $"Error getting blockchain data: [{cryptoCoin}] {txId} -  {ex}");
                }
                await ExecutionTimeLogger.Stop($"PoolWithdrawalBase.FillWithBlockchain {item.Coin} {item.TxId}", st).ConfigureAwait(false);
                if (transDetails == null) return;
                item.Confirmations = (long)transDetails.Confirmations;
                item.FromAddress = transDetails.From;
            });
            await Task.WhenAll(tasks);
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
            if (cryptoCoin.CoinCode == "KDA")
                return await GetKadenaTransactionDeteilsASync(txId, cryptoCoin);
            else
                return await Crypto.GetTransactionDetailsAsync(txId, cryptoCoin);
        }

        private readonly SemaphoreSlim _kadenaSemaphore = new SemaphoreSlim(3);

        private async Task<BlockchainDetail> GetKadenaTransactionDeteilsASync(string txId, CryptoCoin cryptoCoin)
        {
            BlockchainDetail transDetails = null;
            var cts = new CancellationTokenSource();

            if (txId.IndexOf(":") >= 0)
                return await Crypto.GetTransactionDetailsAsync(txId, cryptoCoin);

            var chains = await GetKDAChains();
            var tasks = chains.Select(chain => ProcessChainAsync(txId, chain, cryptoCoin, cts.Token)).ToList();

            while (tasks.Any())
            {
                var completedTask = await Task.WhenAny(tasks);
                tasks.Remove(completedTask);

                try
                {
                    var result = await completedTask;
                    if (result != null)
                    {
                        transDetails = result;
                        cts.Cancel();
                        break;
                    }
                }
                catch (Exception) { }
            }

            if (transDetails == null)
                _logger?.Info("PoolWithdrawalBase.GetKadenaTransactionDeteilsASync", $"Error getting blockchain data: [{cryptoCoin}] {txId}");
            return transDetails;
        }

        private async Task<BlockchainDetail> ProcessChainAsync(string txId, string chain, CryptoCoin cryptoCoin, CancellationToken cancellationToken)
        {
            await _kadenaSemaphore.WaitAsync(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                var txIdWithChain = $"{txId}:{chain}";
                try
                {
                    return await Crypto.GetTransactionDetailsAsync(txIdWithChain, cryptoCoin);
                }
                catch (Exception) 
                {
                    return null;
                }
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            finally
            {
                _kadenaSemaphore.Release();
            }
        }

        protected async Task<PoolWithdrawalData> ComposeResult(NFTHarvestData harvestData, DateTime? from, DateTime? to, List<PoolWithdrawalItem> totalResult, Func<List<PoolWithdrawalItem>, Task> beforeFillBlockchain = null)
        {
            var res = GetSortedAndRanged(totalResult, from, to).ToList();
            if (beforeFillBlockchain != null)
                await beforeFillBlockchain.Invoke(res);
            await FillWithBlockchain(res);
            return new PoolWithdrawalData { PoolType = harvestData.type, WithdrawalItems = res };
        }
    }
}
