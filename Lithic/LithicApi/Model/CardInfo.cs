using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicApi.Model
{
    public class ListCardsReponse : PagedResponse<CardInfo>
    { }

    public class CardInfo
    {
        public DateTime Created { get; set; }
        public string Cvv { get; set; }
        public FundingSource Funding { get; set; }
        public string ExpMonth { get; set; }
        public string ExpYear { get; set; }
        public string Hostname { get; set; }
        public string LastFour { get; set; }
        public string Memo { get; set; }
        public string Pan { get; set; }
        public int SpendLimit { get; set; }
        public SpendLimitDuration SpendLimitDuration { get; set; }
        public CardState State { get; set; }
        public List<string> AuthRuleTokens { get; set; }
        public string Token { get; set; }
        public CardType Type { get; set; }
    }
}