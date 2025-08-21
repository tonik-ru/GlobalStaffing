using System;

namespace SCE.ViaBtc.Common.Models
{
    public class ViaBtcTokenInfo
    {
        public string ViaBtcToken { get; set; }
        public string RefreshToken { get; set; }
        public string UserAgent { get; set; }
        public bool ViaBtcTokenIsActive { get; set; }
        public DateTime UpdatedDate { get; set; }
        public int RefreshIntervalMinutes { get; set; }
    }
}
