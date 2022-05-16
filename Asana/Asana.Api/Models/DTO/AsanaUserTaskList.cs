namespace Asana.Api.Models.DTO
{
    public class AsanaUserTaskList : AsanaBase
    {
        public AsanaBase owner { get; set; }
        public AsanaBase workspace { get; set; }
        public string migration_status { get; set; }
    }
}
