namespace SCE.ViaBtc.Common.Models.ViaBtc
{
    public class CreateSubAccountResponse : BaseResponse
    {
        public SubAccount Data { get; set; }
    }

    public class SubAccount
    {
        public string Account { get; set; }
        public int Id { get; set; }
    }
}
