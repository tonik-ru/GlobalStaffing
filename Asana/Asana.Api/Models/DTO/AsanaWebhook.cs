namespace Asana.Api.Models.DTO
{
    public class AsanaWebhook : AsanaBase
    {
        public bool active { get; set; }
        public AsanaBase resource { get; set; }
        public string target { get; set; }
    }
}
