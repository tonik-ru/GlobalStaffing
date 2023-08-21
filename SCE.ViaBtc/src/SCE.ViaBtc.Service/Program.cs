using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Service
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                ServiceBase[] ServicesToRun;
                ServicesToRun = new ServiceBase[]
                {
                new ViaBtcService()
                };
                ServiceBase.Run(ServicesToRun);
            }
            else
            {
                var s = new ViaBtcService() { IsDebugMode = true };
                s.Start();
                Console.WriteLine("Press any key to stop");
                Console.ReadKey();
                Console.WriteLine("Stopping...");
                s.Stop();
            }
        }
    }
}
