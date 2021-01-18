using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public partial class CreateApiKeyResponse
    {
        public string SessionId { get; set; }
        public string Owner { get; set; }
        public long CreatedAt { get; set; }
        public object ExpiresAt { get; set; }
        public string ApiKey { get; set; }
        public string Type { get; set; }
        public string Desc { get; set; }
        public List<object> DestSrnWhitelist { get; set; }
        public List<object> IpWhitelist { get; set; }
        public string SecretKey { get; set; }
    }
}
