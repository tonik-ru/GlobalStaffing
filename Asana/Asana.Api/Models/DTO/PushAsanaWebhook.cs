using System.Collections.Generic;

namespace Asana.Api.Models.DTO
{
    public class PushAsanaWebhook
    {
        public IEnumerable<AsanaFilter> filters { get; set; }
        public string resource { get; set; } // A resource ID to subscribe to. Many Asana resources are valid to create webhooks on, but higher-level resources require filters.
        public string target { get; set; } // The URL to receive the HTTP POST. The full URL will be used to deliver events from this webhook (including parameters) which allows encoding of application-specific state when the webhook is created.
    }
}
