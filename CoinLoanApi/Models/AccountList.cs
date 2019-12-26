using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinLoanApi.Models
{
    public class AccountList
    {
        public int count { get; set; }
        public List<Account> results { get; set; }
    }
}
