using Asana.Api.Models.DTO;
using System.Collections.Generic;

namespace Asana.Api.Models
{
    public class Project
    {
        public AsanaProject ProjectDetail { get; set; }
        public IEnumerable<AsanaBase> Tasks { get; set; }
        public IEnumerable<AsanaTask> TasksDetails { get; set; }
    }
}
