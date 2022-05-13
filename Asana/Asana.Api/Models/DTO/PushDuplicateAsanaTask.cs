using System.Collections.Generic;

namespace Asana.Api.Models.DTO
{
    public class PushDuplicateAsanaTask
    {
        public string name { get; set; } // The name of the new task.
        public IEnumerable<string> include { get; set; } // The fields that will be duplicated to the new task.
    }
}
