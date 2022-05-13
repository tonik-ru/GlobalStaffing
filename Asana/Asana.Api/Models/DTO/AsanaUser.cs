using System.Collections.Generic;

namespace Asana.Api.Models.DTO
{
    public class AsanaUser : AsanaBase
    {
        public string email { get; set; }
        // TODO: Add Photo
        public object photo { get; set; }
        public IEnumerable<AsanaWorkspace> workspaces { get; set; }
    }
}
