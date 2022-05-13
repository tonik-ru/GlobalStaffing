namespace Asana.Api.Models.DTO
{
    public class DuplicateAsanaTask
    {
        public string gid { get; set; }
        public string resource_type { get; set; }
        public string resource_subtype { get; set; }
        public string status { get; set; }
        public NewTask new_task { get; set; }
    }

    public class NewTask : AsanaBase
    {
        public string resource_subtype { get; set; }
    }
}
