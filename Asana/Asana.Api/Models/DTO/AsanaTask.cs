using System;
using System.Collections.Generic;

namespace Asana.Api.Models.DTO
{
    public class AsanaTask : AsanaBase
    {
        public AsanaBase assignee { get; set; }
        public string assignee_status { get; set; }
        public AsanaBase assignee_section { get; set; } // TODO: assignee_section
        public bool completed { get; set; }

        public DateTime? completed_at { get; set; }
        public DateTime created_at { get; set; }

        public object[] custom_fields { get; set; }
        public DateTime? due_on { get; set; }
        public DateTime? due_date { get; set; }
        public IEnumerable<AsanaBase> followers { get; set; }
        public bool hearted { get; set; }
        public object[] hearts { get; set; }
        public bool liked { get; set; }
        public object[] likes { get; set; }
        public IEnumerable<AsanaBase> members { get; set; }
        public IEnumerable<AsanaMembership> memberships { get; set; }
        public DateTime modified_at { get; set; }
        public string notes { get; set; }
        public int num_hearts { get; set; }
        public int num_likes { get; set; }
        public AsanaBase parent { get; set; }
        public string permalink_url { get; set; }
        public IEnumerable<AsanaBase> projects { get; set; }
        public DateTime? start_at { get; set; }
        public DateTime? start_on { get; set; }
        public object[] tags { get; set; }
        public string resource_subtype { get; set; }
        public AsanaBase workspace { get; set; }
    }
}
