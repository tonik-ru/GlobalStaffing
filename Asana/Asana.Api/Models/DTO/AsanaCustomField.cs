using System.Collections.Generic;

namespace Asana.Api.Models.DTO
{
    public class AsanaCustomField : AsanaBase
    {
        public string type { get; set; }
        public string resource_subtype { get; set; }
        public IEnumerable<AsanaCustomFieldOption> enum_options { get; set; }
    }
}
