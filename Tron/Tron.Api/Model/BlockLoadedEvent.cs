using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Api.Model
{
    public class BlockLoadedEventArgs : EventArgs
    {
        public ulong BlockNumber { get; set; }
        public DateTime BlockTimestamp { get; set; }
    }
}
