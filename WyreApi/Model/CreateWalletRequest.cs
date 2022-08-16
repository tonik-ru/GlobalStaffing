using Microsoft.SqlServer.Server;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public class CreateWalletRequest
    {
        public string Name { get; set; }
        public string CallbackUrl { get; set; }
        public string Notes { get; set; }
        public string Type { get; set; }
    }

    public class UpdateWalletRequest
    {
        public string Name { get; set; }
        public string CallbackUrl { get; set; }
        public string Notes { get; set; }
    }

    public class ListWalletsResponse : PagedResponse<WalletInfo>
    {
    }

    public class PagedResponse<T>
    {
        public List<T> Data { get; set; }
        public int Position { get; set; }
        public int RecordsTotal { get; set; }
        public int RecordsFiltered { get; set; }
    }

    public partial class WalletInfo
    {
        public string Name { get; set; }
        public string Id { get; set; }
        public string Srn { get; set; }
        public Uri CallbackUrl { get; set; }
        public string Notes { get; set; }
        public string PusherChannel { get; set; }
        public string type { get; set; }
        public string status { get; set; }
        public Dictionary<string, string> DepositAddresses { get; set; }
        public Dictionary<string, decimal> TotalBalances { get; set; }
        public Dictionary<string, decimal> AvailableBalances { get; set; }
        public Dictionary<string, decimal> Balances { get; set; }
        public Dictionary<string, decimal> PendingInterestBalances { get; set; }
        public Dictionary<string, decimal> SavingRates { get; set; }
    }

    public class SubAccountFullInfo : WalletInfo
    {
        public string Owner { get; set; }
        [JsonConverter(typeof(UnixDateTimeConverter))]
        public DateTime CreatedAt { get; set; }
    }
}