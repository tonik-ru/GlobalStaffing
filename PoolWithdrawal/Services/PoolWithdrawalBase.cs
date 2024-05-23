using GlobalStaffing;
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

        public PoolWithdrawalBase(string baseUrl)
        {
            _baseUrl = baseUrl;
            _webClient = new WebClient { BaseAddress = _baseUrl };
        }

        public void Dispose()
        {
            _webClient?.Dispose();
        }

        public abstract PoolWithdrawalData GetPoolWithdrawal(NFTHarvestData harvestData, DateTime? from = null, DateTime? to = null);

        protected string ClientCall(string url)
        {
            return Retry(() => _webClient.DownloadString(url));
        }

        protected T Retry<T>(Func<T> func)
        {
            for (int attempt = 1; attempt <= _maxAttempts; attempt++)
            {
                try
                {
                    return func();
                }
                catch (Exception)
                {
                    if (attempt <= _maxAttempts)
                        Thread.Sleep((int)(_intervalAttempts.TotalMilliseconds * attempt));
                    else
                        throw;
                }
            }
            return default;
        }

        protected IEnumerable<PoolWithdrawalItem> GetSortedAndRanged(IEnumerable<PoolWithdrawalItem> items, DateTime? from = null, DateTime? to = null)
        {
            if (from != null || to != null)
                items = items.Where(x => (from == null || x.Date >= from) && (to == null || x.Date <= to));
            return items.OrderByDescending(x => x.Date);
        }

        protected string GenerateRequestErrorMsg(string reqUrl, string respJson)
        {
            return $"Error in response!\r\nRequest url: {reqUrl}\r\nRespose JSON: {respJson}";
        }

        protected Dictionary<string, List<PoolWithdrawalItem>> TotalResToDic(List<PoolWithdrawalItem> totalResult, DateTime? from, DateTime? to)
        {
            var res = new Dictionary<string, List<PoolWithdrawalItem>>();
            foreach (var item in GetSortedAndRanged(totalResult, from, to))
            {
                if (res.ContainsKey(item.Coin))
                    res[item.Coin].Add(item);
                else
                    res[item.Coin] = new List<PoolWithdrawalItem> { item };
            }

            return res;
        }
    }
}
