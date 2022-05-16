using System;
using System.Collections.Generic;

namespace Asana.Api.Models.DTO
{
    public class AsanaProject : AsanaBase
    {
        public bool archived { get; set; }
        public string color { get; set; }
        public bool completed { get; set; }
        public DateTime? completed_at { get; set; }
        public DateTime created_at { get; set; }
        public object current_status { get; set; }
        public object current_status_update { get; set; }
        public object[] custom_fields { get; set; }
        public IEnumerable<AsanaCustomFieldSetting> custom_field_settings { get; set; }
        public string default_view { get; set; }
        public DateTime? due_on { get; set; }
        public DateTime? due_date { get; set; }
        public IEnumerable<AsanaBase> followers { get; set; }
        public bool is_template { get; set; }
        public IEnumerable<AsanaBase> members { get; set; }
        public DateTime modified_at { get; set; }
        public string notes { get; set; }
        public AsanaBase owner { get; set; }
        public string permalink_url { get; set; }
        public bool @public { get; set; }
        public DateTime? start_on { get; set; }
        public AsanaBase team { get; set; }
        public AsanaBase workspace { get; set; }
    }
}
