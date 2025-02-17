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
using PoolDeposits.Model;
using System.Runtime.ExceptionServices;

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
        protected readonly RateLimiter.TimeLimiter _timeConstraint;
        private static readonly HashSet<string> _skippedCoins = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "bells"
        };
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, DateTime> _unknownCoinsErrors = new System.Collections.Concurrent.ConcurrentDictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        public PoolWithdrawalBase(string baseUrl, ILogger logger)
        {
            _logger = logger;
            _baseUrl = baseUrl;
            _webClient = new WebClient { BaseAddress = _baseUrl };
            _timeConstraint = RateLimiter.TimeLimiter.GetFromMaxCountByInterval(GetRateLimits.Requests, GetRateLimits.Interval);
        }

        protected virtual RequestLimits GetRateLimits => new RequestLimits { Interval = TimeSpan.FromSeconds(5), Requests = 5 };

        private static readonly SemaphoreSlim _coinsLocker = new SemaphoreSlim(1, 1);
        protected async Task<CryptoCoin> GetCryptoCoin(string coin)
        {
            if (_coins == null)
            {
                try
                {
                    await _coinsLocker.WaitAsync().ConfigureAwait(false);
                    _coins = await SessionBasket.AllCoins().ConfigureAwait(false);
                }
                finally
                {
                    _coinsLocker.Release();
                }
            }
            return _coins.FirstOrDefault(x => string.Equals(coin, x.CoinCode, StringComparison.InvariantCultureIgnoreCase));
        }

        public void Dispose()
        {
            _webClient?.Dispose();
        }

        public abstract Task<PoolWithdrawalData> GetPoolWithdrawalAsync(NFTHarvestData harvestData, DateTime? from = null, DateTime? to = null);

        protected async Task<string> ClientCall(string url)
        {
            return await Retry(() => _timeConstraint.Perform(() => _webClient.DownloadStringTaskAsync(url))).ConfigureAwait(false);
        }

        //protected async Task<string> ClientGetRedirection(string url)
        //{
        //    return await Retry(async () =>
        //    {
        //        var request = (HttpWebRequest)WebRequest.Create($"{_baseUrl.TrimEnd('/')}/{url.TrimStart('/')}");
        //        request.Method = "GET";
        //        request.AllowAutoRedirect = false;

        //        using (var response = ((HttpWebResponse)await request.GetResponseAsync().ConfigureAwait(false)))
        //        {
        //            if (response.StatusCode == HttpStatusCode.Found || response.StatusCode == HttpStatusCode.Redirect)
        //            {
        //                string location = response.Headers["Location"];
        //                return location;
        //            }
        //            else
        //                return null;
        //        }
        //    }).ConfigureAwait(false);
        //}

        protected async Task<T> Retry<T>(Func<Task<T>> func)
        {
            for (int attempt = 1; attempt <= _maxAttempts; attempt++)
            {
                bool wasException = false;
                try
                {
                    return await func().ConfigureAwait(false);
                }
                catch (Exception)
                {
                    if (attempt < _maxAttempts)
                        wasException = true; // Thread.Sleep((int)(_intervalAttempts.TotalMilliseconds/* * attempt*/));
                    else
                        throw;
                }
                if (wasException)
                    await Task.Delay(_intervalAttempts).ConfigureAwait(false);
            }
            return default;
        }

        protected IEnumerable<PoolWithdrawalItem> GetSortedAndRanged(IEnumerable<PoolWithdrawalItem> items, DateTime? from = null, DateTime? to = null)
        {
            //items = items.Where(x=>!new string[] { "LKY", "JKC", "PEP" }.Contains(x.Coin)); // remove unnecessary coins
            items = items.Where(x => x.Coin != "LKY" || !string.IsNullOrWhiteSpace(x.TxId)); // remove empty LKY txIDs
            if (items.Any(x => string.IsNullOrWhiteSpace(x.TxId) || (!string.IsNullOrWhiteSpace(x.Status) && x.Status.ToUpper() != "PAID")))
                return new List<PoolWithdrawalItem>();
            if (from != null || to != null)
                items = items.Where(x => (from == null || x.Date >= from) && (to == null || x.Date <= to));
            return items.OrderByDescending(x => x.Date);
        }

        protected string GenerateRequestErrorMsg(string reqUrl, string respJson)
        {
            return $"Error in response!\r\nRequest url: {_baseUrl}{reqUrl}\r\nRespose JSON: {respJson}";
        }

        public async Task FillWithBlockchain(List<PoolWithdrawalItem> items)
        {
            if (items.Count == 0) return;
            var retryCount = 3;
            var executionLimit = TimeSpan.FromSeconds(20);
            var tasks = items.Select(async item =>
            {
                var cryptoCoin = await GetCryptoCoin(item.Coin).ConfigureAwait(false);
                if (cryptoCoin == null)
                {
                    if (_skippedCoins.Contains(item.Coin))
                    {
                        item.Confirmations = -1; // small kludge to avoid unconfirmed date in spGetLatestPoolDeposits
                    }
                    else
                    {
                        if (_unknownCoinsErrors.TryGetValue(item.Coin, out var errorDate) && errorDate.AddDays(1) > DateTime.Now) // log error about unknown coinCode
                            return;
                        _logger?.Info("PoolWithdrawalBase.FillWithBlockchain", $"Unknown Coin code: {item.Coin}");
                        _unknownCoinsErrors[item.Coin] = DateTime.Now;
                    }
                    return;
                }
                var txId = item.TxId;
                var st = ExecutionTimeLogger.Start();
                BlockchainDetail transDetails = null;
                try
                {
                    var blockTasks = new List<Task>();
                    ExceptionDispatchInfo edi = null;
                    for (var i = 0; i < retryCount; i++) 
                    {
                        var task = Task.Run(async () =>
                        {
                            try
                            {
                                var curTransDetails = await GetTransactionDetailsAsync(txId, cryptoCoin).ConfigureAwait(false);
                                if (transDetails == null)
                                    transDetails = curTransDetails;
                            }
                            catch (Exception ex)
                            {
                                edi = ExceptionDispatchInfo.Capture(ex);
                            }   
                        });
                        blockTasks.Add(task);

                        var completedTask = await Task.WhenAny(task, Task.Delay(executionLimit));
                        if (completedTask == task)
                            break;
                    }
                    while (transDetails == null && blockTasks.Any())
                    {
                        var completed = await Task.WhenAny(blockTasks).ConfigureAwait(false);
                        blockTasks.Remove(completed);
                    }
                    if (transDetails == null)
                        edi?.Throw();
                }
                catch (Exception ex)
                {
                    _logger?.Info("PoolWithdrawalBase.FillWithBlockchain", $"Error getting blockchain data: [{cryptoCoin}] {txId} -  {ex}");
                }
                finally
                {
                    ExecutionTimeLogger.Stop($"PoolWithdrawalBase.FillWithBlockchain{(transDetails == null ? "(interrupted/failed)" : "")} {item.Coin} {item.TxId}", st).ConfigureAwait(false).GetAwaiter().GetResult();
                }
                if (transDetails == null) return;
                item.Confirmations = (long)transDetails.Confirmations;
                item.FromAddress = transDetails.From;
            });
            await Task.WhenAll(tasks).ConfigureAwait(false);
        }

        private async Task<List<string>> GetKDAChains()
        {
            try
            {
                return await SessionBasket.GetKDAChains();
            }
            catch (Exception ex)
            {
                _logger.Info("PoolWithdrawalBase.GetKDAChains", $"Cant get KDAChains, will used 0 chain. Error: {ex}");
            }
            return new List<string> { "0", "2" };
            //return new string[] {"0", "2"}.ToList();
            //if (_kdaChains != null) return _kdaChains;
            //var accessor = BlockchainAccessorFactory.GetKadenaAccessor(null);
            //await accessor.InitClient(false).ConfigureAwait(false);
            //var kdaChains = accessor.GetChainVariants();
            //if (kdaChains != null && kdaChains.Any())
            //{
            //    _kdaChains = kdaChains;
            //}
            //else
            //{
            //    _kdaChains = Enumerable.Range(0, 20)
            //                   .Select(num => num.ToString())
            //                   .ToList();
            //}
            //return _kdaChains;
        }

        protected async Task<BlockchainDetail> GetTransactionDetailsAsync(string txId, CryptoCoin cryptoCoin)
        {
            if (cryptoCoin.CoinCode == "KDA")
                return await GetKadenaTransactionDetailsAsync(txId, cryptoCoin).ConfigureAwait(false);
            else
                return await Crypto.GetTransactionDetailsAsync(txId, cryptoCoin).ConfigureAwait(false);
        }

        private readonly SemaphoreSlim _kadenaSemaphore = new SemaphoreSlim(3);

        private async Task<BlockchainDetail> GetKadenaTransactionDetailsAsync(string txId, CryptoCoin cryptoCoin)
        {
            BlockchainDetail transDetails = null;
            var cts = new CancellationTokenSource();

            if (txId.IndexOf(":") >= 0)
                return await Crypto.GetTransactionDetailsAsync(txId, cryptoCoin).ConfigureAwait(false);

            var chains = await GetKDAChains().ConfigureAwait(false);
            var tasks = chains.Select(chain => ProcessChainAsync(txId, chain, cryptoCoin, cts.Token)).ToList();

            while (tasks.Any())
            {
                var completedTask = await Task.WhenAny(tasks).ConfigureAwait(false);
                tasks.Remove(completedTask);

                try
                {
                    var result = await completedTask.ConfigureAwait(false);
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
            await _kadenaSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                var txIdWithChain = $"{txId}:{chain}";
                try
                {
                    return await Crypto.GetTransactionDetailsAsync(txIdWithChain, cryptoCoin).ConfigureAwait(false);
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

        protected virtual Task BeforeFillBlockchain(List<PoolWithdrawalItem> list)
        {
            return Task.CompletedTask;
        }

        protected async Task<PoolWithdrawalData> ComposeResult(NFTHarvestData harvestData, DateTime? from, DateTime? to, List<PoolWithdrawalItem> totalResult)
        {
            var res = GetSortedAndRanged(totalResult, from, to).ToList();
            await BeforeFillBlockchain(res).ConfigureAwait(false);
            await FillWithBlockchain(res).ConfigureAwait(false);
            return new PoolWithdrawalData { PoolType = harvestData.type, WithdrawalItems = res };
        }
    }
}
