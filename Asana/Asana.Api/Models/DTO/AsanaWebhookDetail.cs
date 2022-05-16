using System;
using System.Collections.Generic;

namespace Asana.Api.Models.DTO
{
    public class AsanaWebhookDetail : AsanaBase
    {
        public bool active { get; set; }
        public DateTime created_at { get; set; }
        public DateTime? last_failure_at { get; set; }
        public string last_failure_content { get; set; }
        public DateTime? last_success_at { get; set; }
        public AsanaBase resource { get; set; }
        public string target { get; set; }
        public IEnumerable<AsanaFilter> filters { get; set; }
    }

}
