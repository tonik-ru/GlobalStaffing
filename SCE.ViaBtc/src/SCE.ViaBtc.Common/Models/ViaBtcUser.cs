using Newtonsoft.Json;
using System;

namespace SCE.ViaBtc.Common.Models
{
    public class ViaBtcUser
    {
        public ViaBtcUser()
        {
            ViaBtcTokenInfo = new ViaBtcTokenInfo();
            AntpoolTokenInfo = new ViaBtcTokenInfo();
            F2PoolTokenInfo = new ViaBtcTokenInfo();
            EmcdTokenInfo = new ViaBtcTokenInfo();
            BBASettings = new BBASettings();
            ViaBtcRequestTimes = new RequestTimes();
            AntpoolRequestTimes = new RequestTimes();
            F2PoolRequestTimes = new RequestTimes();
            EmcdRequestTimes = new RequestTimes();
        }

        public string Email { get; set; } // for internal understanding 
        public string ApiKey { get; set; } // associated api key for web extension/telegram bot/EDF 
        public string MiningcoreApiKey { get; set; }
        public EmailConfig AntpoolEmailConfig { get; set; }
        public EmailConfig EmailConfig { get; set; }
        public EmailConfig F2PoolEmailConfig { get; set; }
        public EmailConfig EmcdEmailConfig { get; set; }
        public TelegramUser TelegramUser { get; set; }
        public ViaBtcTokenInfo AntpoolTokenInfo { get; set; }
        public ViaBtcTokenInfo ViaBtcTokenInfo { get; set; }
        public ViaBtcTokenInfo F2PoolTokenInfo { get; set; }
        public ViaBtcTokenInfo EmcdTokenInfo { get; set; }
        public BBASettings BBASettings { get; set; }
        public int ViaBtcSomeAccToPushApis { get; set; }
        public int AntpoolSomeAccToPushApis { get; set; }
        public string GuardSecretKey { get; set; }
        public string F2PoolGuardSecretKey { get; set; }
        public string EmcdGuardSecretKey { get; set; }
        public string CheckEmailsFrom { get; set; }
        public string AntpoolCheckEmailsFrom { get; set; }
        public string EmcdCheckEmailsFrom { get; set; }
        [JsonIgnore]
        public bool IsBusy { get; set; }
        public RequestTimes ViaBtcRequestTimes { get; set; }
        public RequestTimes AntpoolRequestTimes { get; set; }
        public RequestTimes F2PoolRequestTimes { get; set; }
        public RequestTimes EmcdRequestTimes { get; set; }
        public string F2PoolCheckEmailsFrom { get; set; }
    }

    
}
