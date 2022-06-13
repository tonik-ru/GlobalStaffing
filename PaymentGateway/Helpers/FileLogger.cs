using System;
using System.IO;

namespace PaymentGateway.Helpers
{
    public static class FileLogger
    {
        private static object _lockObject = new object();
        private const string LOG_FILE_PATH = @"C:\log\PaymentGatewayError.txt";

        public static void ReportToLog(string id, string entry, Exception ex)
        {
            try
            {
                Directory.CreateDirectory(@"C:\log");
                string data = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{id}] - {entry}{Environment.NewLine}";
                if (ex != null)
                {
                    data += $"{ex}{Environment.NewLine}";
                    if(ex.InnerException != null)
                        data += $"INNER - {ex.InnerException.Message}{Environment.NewLine}";
                }
                    
                lock (LOG_FILE_PATH)
                {
                    File.AppendAllText(LOG_FILE_PATH, data + Environment.NewLine);
                }
            }
            catch
            {
                //ignore
            }
        }
    }
}