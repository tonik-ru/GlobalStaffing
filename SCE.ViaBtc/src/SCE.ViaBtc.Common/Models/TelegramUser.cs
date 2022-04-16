using System;
using System.Web.Script.Serialization;

namespace SCE.ViaBtc.Common.Models
{
    public class TelegramUser
    {
        public long UserId { get; set; }
        public DateTime LastNotifyMessageSend { get; set; }
    }
}
