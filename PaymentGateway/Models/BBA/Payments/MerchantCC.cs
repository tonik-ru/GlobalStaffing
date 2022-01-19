using System.Data;

namespace PaymentGateway.Models.BBA.Payments
{
    public class MerchantCC
    {
        public void PopulateMerchantCC(DataRow dataRow)
        {
            ClientId = dataRow.Field<int?>("clientID");
            Bin = dataRow.Field<string>("bin");
            CCId = dataRow.Field<int?>("ccID");
        }

        public int? ClientId { get; set; }
        public string Bin { get; set; }
        public int? CCId { get; set; }
    }
}