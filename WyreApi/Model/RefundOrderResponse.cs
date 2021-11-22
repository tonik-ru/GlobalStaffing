namespace WyreApi.Model
{
    public class RefundOrderResponse
    {
        public string WalletOrderId { get; set; }
        public long CreatedAt { get; set; }
        public string Requester { get; set; }
        public string Status { get; set; }
        public long FinishedAt { get; set; }
        public string FailedReason { get; set; }
    }
}
