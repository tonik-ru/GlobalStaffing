namespace SCE.ViaBtc.Common.Models
{
    public class BBASettings
    {
        public string BBAGatewayApiKey { get; set; }
        public string BBAGatewaySecret { get; set; }
        public string HarvestDataAccessKey { get; set; }
        public string HarvestAntpoolDataAccessKey { get; set; }
        public int HarvestDataType { get; set; }
        public int HarvestAntpoolDataType { get; set; }
        public int HarvestF2PoolDataType { get; set; }
        public string HarvestAntpoolApiKey { get; set; }
        public string HarvestF2PoolApiKey { get; set; }
    }
}
