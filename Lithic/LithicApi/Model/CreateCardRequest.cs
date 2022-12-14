using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicApi.Model
{
    public class CreateCardRequest
    {
        public CardType Type { get; set; }
        public string Memo { get; set; }
        public int SpendLimit { get; set; }
        public string SpendLimitDuration { get; set; }
        public CardState State { get; set; }
        public string FundingToken { get; set; }
        public string CardProgramToken { get; set; }
        public int ExpMonth { get; set; }
        public int ExpYear { get; set; }
        public string AccountToken { get; set; }
        public string Pin { get; set; }
        public string ProductId { get; set; }
        public object ShippingAddress { get; set; }
        public string ShippingMethod { get; set; }
        public string AuthRuleToken { get; set; }
    }
}
