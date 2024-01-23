using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models
{
    public class RequestTimes
    {
        public DateTime LastEmailRequestTime { get; set; }
        public DateTime LastEmailReceiveTime { get; set; }
        public DateTime LastSetPymentRequestTime { get; set; }
    }
}
