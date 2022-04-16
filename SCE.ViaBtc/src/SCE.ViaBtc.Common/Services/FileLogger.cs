using System;
using System.Globalization;
using System.IO;
using SCE.ViaBtc.Common.Interfaces;

namespace SCE.ViaBtc.Common.Services
{
    public class FileLogger : ILogger
    {
        private static object _lockObject = new object();
        public bool DetailLog { get; set; } = false;

        public void LogDebug(string message)
        {
            ReportToLog(message, null);
        }

        public void LogInfo(string message)
        {
            ReportToLog(message, null);
        }

        public void LogTrace(string message)
        {
            if (DetailLog)
                ReportToLog(message, null);
        }

        public void LogError(string message, Exception ex)
        {
            ReportToLog(message, ex);
        }

        private void ReportToLog(string entry, Exception ex)
        {
            try
            {
                var logsDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
                lock (logsDirectory)
                {
                    if (!Directory.Exists(logsDirectory))
                        Directory.CreateDirectory(logsDirectory);
                }

                string fileName = $"{logsDirectory}\\ServiceErrors{DateTime.Now:yyyyMMdd}.txt";
                string data = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} - {entry}{Environment.NewLine}";
                if (ex != null)
                    data += $"{ex}{Environment.NewLine}";
                lock (fileName)
                {
                    File.AppendAllText(fileName, data);
                }

                if (!System.Threading.Monitor.TryEnter(_lockObject)) return;
                try
                {
                    foreach (string file in Directory.GetFiles(logsDirectory, $"ServiceErrors*.txt"))
                    {
                        string strDt = Path.GetFileNameWithoutExtension(file).Substring(13);
                        DateTime dt1 = DateTime.ParseExact(strDt, "yyyyMMdd", CultureInfo.InvariantCulture);
                        if (dt1 < DateTime.Today.AddDays(-7))
                        {
                            File.Delete(file);
                        }
                    }
                }
                finally
                {
                    System.Threading.Monitor.Exit(_lockObject);
                }
            }
            catch
            {
                //ignore
            }
        }
    }
}
