using System.Collections.Generic;

namespace SCE.ViaBtc.Common.Models
{
    public class Settings 
    {
        public Settings()
        {
            ViaBtcUsers = new List<ViaBtcUser>();
        }

        public string ViaBtcServiceHostUrl { get; set; }
        public string BBAGatewayUrl { get; set; }
        public string TelegramBotToken { get; set; }
        public double TelegramBotMessageFreqInMinutes { get; set; }
        public List<ViaBtcUser> ViaBtcUsers { get; set; }
    }
}
