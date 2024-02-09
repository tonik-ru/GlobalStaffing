using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Antpool
{
    public class GetAccountMergeWalletResponse : BaseResponse<MergeWalletData>
    {
    }


    public class MergeWalletData
    {
        public string otherWallet { get; set; }
        public string coinType { get; set; }
        public string mergeCoin { get; set; }
        public string userId { get; set; }
        public string wallet { get; set; }
        public Walletchangedresult walletChangedResult { get; set; }
    }

    public class Walletchangedresult
    {
        public string changedCoinType { get; set; }
        public string type { get; set; }
        public bool changed { get; set; }
        public string recoveryPayDate { get; set; }
    }

}
