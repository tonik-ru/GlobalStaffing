using System.Collections.Generic;

namespace Asana.Api.Models.DTO
{
    public class AsanaFilter
    {
        public string action { get; set; } // The type of change on the resource to pass through the filter. For more information refer to Event.action in the Event schema. This can be one of changed, added, removed, deleted, and undeleted depending on the nature of what has occurred on the resource.
        public IEnumerable<string> fields { get; set; } // Conditional. A whitelist of fields for events which will pass the filter when the resource is changed. These can be any combination of the fields on the resources themselves. This field is only valid for action of type changed
        public string resource_subtype { get; set; } // The resource subtype of the resource that the filter applies to. This should be set to the same value as is returned on the resource_subtype field on the resources themselves.
        public string resource_type { get; set; } // The type of the resource which created the event when modified; for example, to filter to changes on regular tasks this field should be set to task.
    }

}
