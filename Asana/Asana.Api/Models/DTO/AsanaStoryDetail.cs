using System;

namespace Asana.Api.Models.DTO
{
    public class AsanaStoryDetail : AsanaBase
    {
        public DateTime created_at { get; set; }
        public AsanaBase created_by { get; set; }
        public bool hearted { get; set; }
        public object[] hearts { get; set; }
        public bool is_edited { get; set; }
        public bool is_pinned { get; set; }
        public bool liked { get; set; }
        public object[] likes { get; set; }
        public int num_hearts { get; set; }
        public int num_likes { get; set; }
        public object[] previews { get; set; }
        public string resource_subtype { get; set; }
        public string source { get; set; }
        public string text { get; set; }
        public string type { get; set; }
        public AsanaBase target { get; set; }
    }
}
