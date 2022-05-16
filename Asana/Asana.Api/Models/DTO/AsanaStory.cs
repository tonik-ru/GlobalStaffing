using System;

namespace Asana.Api.Models.DTO
{
    public class AsanaStory : AsanaBase
    {
        public DateTime created_at { get; set; }
        public AsanaBase created_by { get; set; }
        public string resource_subtype { get; set; }
        public string text { get; set; }
        public string type { get; set; }
    }
}
