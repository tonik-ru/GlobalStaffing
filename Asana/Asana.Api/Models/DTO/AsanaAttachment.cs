using System;

namespace Asana.Api.Models.DTO
{
    public class AsanaAttachment : AsanaBase
    {
        public DateTime created_at { get; set; }
        public string download_url { get; set; }
        public string host { get; set; }
        public AsanaBase parent { get; set; }
        public string permanent_url { get; set; }
        public string resource_subtype { get; set; }
        public string view_url { get; set; }
    }
}
