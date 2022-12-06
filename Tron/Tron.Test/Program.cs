using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Test
{
    class Program
    {
        static void Main(string[] args)
        {
            var t = new TestApp();
            //t.SendTRX().Wait();
            t.LoadTransactions().Wait();
        }
    }
}
