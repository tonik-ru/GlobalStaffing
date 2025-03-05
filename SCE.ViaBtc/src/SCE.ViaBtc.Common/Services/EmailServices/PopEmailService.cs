using SCE.ViaBtc.Common.Interfaces;
using SCE.ViaBtc.Common.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ActiveUp.Net.Mail;
using ActiveUp.Net.Security;


namespace SCE.ViaBtc.Common.Services.EmailServices
{
    public class PopEmailService : BaseEmailActiveUpService, IEmailService
    {
        private Pop3Client _client;

        public PopEmailService(ILogger logger, EmailConfig srv) : base(logger, srv)
        {
        }

        private Pop3Client Client
        {
            get
            {
                if (_client == null) { _client = GetPopClient(_srv); }
                return _client;
            }
        }

        private Pop3Client GetPopClient(EmailConfig srv)
        {
            var client = new ActiveUp.Net.Mail.Pop3Client();
            if (srv.EncryptionType == Enums.EncryptionType.SSL || srv.EncryptionType == Enums.EncryptionType.TLS)
            {
                var sh = new SslHandShake(srv.Server, System.Security.Authentication.SslProtocols.Tls12, MyServerCertificateValidationCallback);
                client.ConnectSsl(srv.Server, srv.Port, sh);
                client.Login(srv.Username, srv.Password);
            }
            else
                client.Connect(srv.Server, srv.Port, srv.Username, srv.Password);
            return client;
        }

        public void Disconnect()
        {
            _client?.Disconnect();
            _client?.Dispose();
            _client = null;
        }

        public string GetEmailCode(DateTime receivedFrom, DateTime receivedTo, IEnumerable<string> emailsFrom, string subject, string codeRegex, CancellationToken cancellationTokenSource)
        {
            var msgCount = Client.MessageCount;
            _logger?.LogTrace("Total messages in " + _srv.Username + " is " + msgCount);

            for (int i = 1; i <= msgCount; i++)
            {
                if (cancellationTokenSource.IsCancellationRequested)
                    return null;
                if (i % 100 == 0)
                    _logger?.LogTrace("Processed " + i + " records (" + (int)(i * 100 / msgCount) + "%)");

                int msgIdx = msgCount + 1 - i;
                var msgHeader = Client.RetrieveHeaderObject(msgIdx);
                var date = ExtractDate(msgHeader);

                if (date <= receivedFrom)
                {
                    _logger?.LogTrace($"Date: {receivedFrom} reached. Other messages will be skipped");
                    break;
                }

                if (date > receivedTo)
                    continue;

                string msgID = null;
                if (date >= receivedFrom && date <= receivedTo)
                {
                    if (!CheckHeader(msgHeader, emailsFrom, subject, out msgID))
                        continue;
                }

                var msg = Client.RetrieveMessageObject(msgIdx);
                if (cancellationTokenSource.IsCancellationRequested)
                    return null;
                return FindCode(msg, codeRegex);
            }

            return null;
        }

        public DateTime GetLastEmailDate()
        {
            try
            {
                var msgCount = Client.MessageCount;
                if (msgCount == 0)
                    return DateTime.MinValue;
                var msgHeader = Client.RetrieveHeaderObject(msgCount);
                return ExtractDate(msgHeader);
            }
            catch (Exception)
            {
                return DateTime.MinValue;
            }
        }

        public void ResetClient()
        {
            var prev = _client;
            _client = null;
            prev?.Dispose();
        }
    }
}
