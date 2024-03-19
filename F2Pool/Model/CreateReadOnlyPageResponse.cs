using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool.Model
{
    public class CreateReadOnlyPageResponse : BaseResponse
    {
        public string mining_user_name { get; set; }
        public ReadOnlyPage page { get; set; }
    }
}
