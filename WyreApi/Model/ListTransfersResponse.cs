using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public class ListTransfersResponse
    {
        public List<TransferResponse> data { get; set; }
        public int position { get; set; }
        public int recordsTotal { get; set; }
        public int recordsFiltered { get; set; }
    }
}
