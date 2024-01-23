using SCE.ViaBtc.Common.Enums;

namespace SCE.ViaBtc.Common.Models
{
    public class EmailConfig
    {
        public string Server { get; set; }
        public int Port { get; set; }

        public string Username { get; set; }
        public string Password { get; set; }
        public string CheckEmailsFrom { get; set; }

        public EncryptionType EncryptionType { get; set; }
        public ServerType ServerType { get; set; }
    }
}
