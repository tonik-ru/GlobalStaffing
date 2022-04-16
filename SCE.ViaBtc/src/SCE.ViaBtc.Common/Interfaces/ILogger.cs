using System;

namespace SCE.ViaBtc.Common.Interfaces
{
    public interface ILogger
    {
        void LogDebug(string message);
        void LogTrace(string message);
        void LogInfo(string message);
        void LogError(string message, Exception ex);
    }
}
