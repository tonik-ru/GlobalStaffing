using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoolWithdrawal.Model.DTO.Antpool
{

    public class AntpoolDto
    {
        public string code { get; set; }
        public string msg { get; set; }
        public Data data { get; set; }
    }

    public class Data
    {
        public Item[] items { get; set; }
        public string[] auxCoinList { get; set; }
        public decimal pageNum { get; set; }
        public decimal totalPage { get; set; }
        public decimal? pageSize { get; set; }
        public decimal? totalRecord { get; set; }
    }

    public class Item
    {
        //public int payId { get; set; }
        public long creatDate { get; set; }
        public string amount { get; set; }
        //public string status { get; set; }
        public string walletAddress { get; set; }
        public string transactionHash { get; set; }
        //public string transactionLink { get; set; }
        //public string type { get; set; }
        //public object subPayList { get; set; }
    }

}
