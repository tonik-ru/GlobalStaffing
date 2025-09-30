using ActiveUp.Net.Groupware.vCalendar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models
{
    public class GetNftResponse : BaseBBAResponse
    {
        public GetNFTsResult GetNFTsResult { get; set; }
    }

    public class GetNFTsResult
    {
        public List<AccountNFT> nfts { get; set; }
    }

    public class AccountNFT
    {
        public int id { get; set; }
        public string name { get; set; }
        public List<NFTHarvestData> harvestList { get; set; }
    }

    public class NFTHarvestData
    {
        public eNFTHarvestDataType type { get; set; }
        //public int type { get; set; }
        public string accessKey { get; set; }
        public string userID { get; set; }
        public string apiKey { get; set; }
        public string accountName { get; set; }
        public string minimalPaymentAmount { get; set; }
        public string coinCode { get; set; }

        public int hashrateDividePower { get; set; }
        public string hashratePresentation { get; set; }
    }

    public enum eNFTHarvestDataType
    {
        None = 0,
        viaBTC = 1,
        eZil = 2,
        Antpool = 3,
        niceHash = 4,
        F2Pool = 5,
        emcd = 6,
        Miningcore = 7
    }
}
