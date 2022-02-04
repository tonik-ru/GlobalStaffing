using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public class CreateUserRequest
    {
        public List<string> Blockchains { get; set; }
        public List<string> Scopes { get; set; }
        public bool Immediate { get; set; }
        public UserFieldsList Fields { get; set; }
    }

    public class UserFieldsList : Dictionary<string, object>
    {

    }

    public class UserInfo
    {
        public string Id { get; set; }
        public string Status { get; set; }
        public string PartnerId { get; set; }
        public string Type { get; set; }
        [JsonConverter(typeof(EpochTimeConverter))]
        public DateTime CreatedAt { get; set; }
        public Dictionary<string, string> DepositAddresses { get; set; }
        public Dictionary<string, decimal> TotalBalances { get; set; }
        public Dictionary<string, decimal> AvailableBalances { get; set; }
        public Fields Fields { get; set; }
    }

    public class Fields : Dictionary<string, UserFieldValue>
    {

    }

    public class UserFieldValue
    {
        public object value { get; set; }
        public object error { get; set; }
        public string status { get; set; }
    }
}
