using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinChangeApi.Model
{
    public class Product
    {
        public string product { get; set; }
        public List<Offer> offering { get; set; }
    }
}
