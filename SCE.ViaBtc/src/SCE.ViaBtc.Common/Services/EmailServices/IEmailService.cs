using System;
using System.Collections.Generic;
using System.Threading;

namespace SCE.ViaBtc.Common.Services
{
    public interface IEmailService
    {
        DateTime LastMessageDate { get; set; }

        void Disconnect();
        string GetEmailCode(DateTime receivedFrom, DateTime receivedTo, IEnumerable<string> emailsFrom, string subject, string codeRegex, CancellationToken cancellationTokenSource);
        DateTime GetLastEmailDate();
        void ResetClient();
    }
}