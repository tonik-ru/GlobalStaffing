using System;

namespace SCE.ViaBtc.Common.Models
{
    public class ViaBtcUser
    {
        public ViaBtcUser()
        {
            ViaBtcTokenInfo = new ViaBtcTokenInfo();
            BBASettings = new BBASettings();
        }

        public string Email { get; set; } // for internal understanding 
        public string ApiKey { get; set; } // associated api key for web extension/telegram bot/EDF 
        public EmailConfig EmailConfig { get; set; }
        public TelegramUser TelegramUser { get; set; }
        public ViaBtcTokenInfo ViaBtcTokenInfo { get; set; }
        public BBASettings BBASettings { get; set; }
        public int ViaBtcSomeAccToPushApis { get; set; }
        public string GuardSecretKey { get; set; }
        public string CheckEmailsFrom { get; set; }
        public bool IsBusy { get; set; }
        public DateTime LastEmailRequestTime { get; set; }
        public DateTime LastEmailReceiveTime { get; set; }
        public DateTime LastSetPymentRequestTime { get; set; }
    }
}
