using Asana.Api.Interfaces;

namespace Asana.Api.Models.DTO
{
    public class AsanaBase : IAsanaBase
    {
        public string gid { get; set; }
        public string name { get; set; }
        public string resource_type { get; set; }

        public override string ToString()
        {
            return $"[{name}] [{gid}]";
        }
    }
}
