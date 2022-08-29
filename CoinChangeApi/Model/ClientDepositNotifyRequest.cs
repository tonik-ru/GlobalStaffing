using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinChangeApi.Model
{
    public class ClientDepositNotifyRequest : DepositNotifyRequest
    {
        public string client_id;
    }
}
