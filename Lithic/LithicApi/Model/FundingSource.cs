using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicApi.Model
{
    public class ListFundingSourcesResponse : PagedResponse<FundingSource>
    {
    }

    public class FundingSource
    {
        public string AccountName { get; set; }
        public DateTime Created { get; set; }
        public string LastFour { get; set; }
        public string Nickname { get; set; }
        public string State { get; set; }
        public string Token { get; set; }
        public FundingSourceType Type { get; set; }
    }
}
