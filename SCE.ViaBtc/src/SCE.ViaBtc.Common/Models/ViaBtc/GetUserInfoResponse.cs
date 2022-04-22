namespace SCE.ViaBtc.Common.Models.ViaBtc
{
    public class GetUserInfoResponse : BaseResponse
    {
        public AccountInfo Data { get; set; }
    }

    public class AccountInfo
    {
        public string account { get; set; }
        public string account_type { get; set; }
        public int id { get; set; }
        public string lang { get; set; }
    }

}
