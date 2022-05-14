using System;
using System.Collections.Generic;

namespace Asana.Api.Models.DTO
{
    public class AsanaCustomFieldSetting : AsanaBase
    {
        public AsanaCustomField custom_field { get; set; }
       
    }

    public class AsanaCustomField : AsanaBase
    {
        public string type { get; set; }
        public string resource_subtype { get; set; }
        public bool is_important { get; set; }
        public IEnumerable<AsanaCustomFieldOption> enum_options { get; set; }
    }

    public class AsanaCustomFieldOption : AsanaBase
    {
        public string color { get; set; }
        public bool enabled { get; set; }
    }
}
