using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Api.Model
{
    public class PreparedTransaction
    {
        public Transaction transaction { get; set; }
        public string[] signatures { get; set; }
    }
}
