#region using

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using ActiveUp.Net.Mail;
using ActiveUp.Net.Security;
using SCE.ViaBtc.Common.Interfaces;
using SCE.ViaBtc.Common.Models;

#endregion

namespace SCE.ViaBtc.Common.Services.EmailServices
{
    public class ImapEmailService : BaseEmailActiveUpService, IEmailService
    {
        private Imap4Client _imapClient;
        private const string inboxFolder = "INBOX";

        public ImapEmailService(ILogger logger, EmailConfig srv) : base(logger, srv)
        {
        }

        private Imap4Client Client
        {
            get
            {
                if (_imapClient == null) { _imapClient = GetImapClient(_srv); }
                return _imapClient;
            }
        }

        public void ResetClient()
        {
            var prev = _imapClient;
            _imapClient = null;
            prev?.Dispose();
        }

        public DateTime GetLastEmailDate()
        {
            try
            {
                var inbox = Client.SelectMailbox(inboxFolder);
                var msgCount = inbox.MessageCount;
                if (msgCount == 0)
                    return DateTime.MinValue;
                var msgHeader = inbox.Fetch.HeaderObject(msgCount);
                return ExtractDate(msgHeader);
            }
            catch (Exception)
            {
                return DateTime.MinValue;
            }
        }

        public void Disconnect()
        {
            _imapClient?.Disconnect();
            _imapClient?.Dispose();
            _imapClient = null;
        }

        public string GetEmailCode(DateTime receivedFrom, DateTime receivedTo, IEnumerable<string> emailsFrom, string subject, string codeRegex, System.Threading.CancellationToken cancellationTokenSource)
        {
            var inbox = Client.SelectMailbox(inboxFolder);
            var msgCount = inbox.MessageCount;
            _logger?.LogTrace("Total messages in " + _srv.Username + " is " + msgCount);

            for (int i = 1; i <= msgCount; i++)
            {
                if (cancellationTokenSource.IsCancellationRequested)
                    return null;
                if (i % 100 == 0)
                    _logger?.LogTrace("Processed " + i + " records (" + (int)(i * 100 / msgCount) + "%)");

                int msgIdx = msgCount + 1 - i;
                var msgHeader = inbox.Fetch.HeaderObject(msgIdx);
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

                var msgc = inbox.SearchParse($"HEADER \"MESSAGE-ID\" \"{msgID}\"");
                //var msg = inbox.Fetch.MessageObject(msgIdx);
                if (cancellationTokenSource.IsCancellationRequested)
                    return null;
                return FindCode(msgc.Count > 0 ? msgc[0] : null, codeRegex);
            }

            return null;
        }

        protected virtual Imap4Client GetImapClient(EmailConfig srv)
        {
            var imapClient = new ActiveUp.Net.Mail.Imap4Client();
            if (srv.EncryptionType == Enums.EncryptionType.SSL || srv.EncryptionType == Enums.EncryptionType.TLS)
            {
                var sh = new SslHandShake(srv.Server, System.Security.Authentication.SslProtocols.Tls12, MyServerCertificateValidationCallback);
                imapClient.ConnectSsl(srv.Server, srv.Port, sh);
                imapClient.Login(srv.Username, srv.Password);
            }
            else
                imapClient.Connect(srv.Server, srv.Port, srv.Username, srv.Password);
            return imapClient;
        }
    }
}
