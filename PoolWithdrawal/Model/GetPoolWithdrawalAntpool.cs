using PoolWithdrawal.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoolDeposits.Model
{
    public class GetPoolWithdrawalAntpool
    {
        public List<PoolWithdrawalItem> Items { get; set; }
        public IEnumerable<string> Coins { get; set; }
    }
}
