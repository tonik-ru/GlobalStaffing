namespace Asana.Api.Models.DTO
{
    public class AsanaCustomFieldSetting : AsanaBase
    {
        public AsanaCustomField custom_field { get; set; }
        public bool is_important { get; set; }
        public AsanaBase parent { get; set; }
        public AsanaBase project { get; set; }
    }
}
