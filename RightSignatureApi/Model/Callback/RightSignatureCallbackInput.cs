using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RightSignatureApi.Model.Callback
{
    public class RightSignatureCallbackInput
    {
        public string CallbackType { get; set; }
        public string Id { get; set; }
        public string Event { get; set; }
        public string DocumentState { get; set; }
        public string Status { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }
}
