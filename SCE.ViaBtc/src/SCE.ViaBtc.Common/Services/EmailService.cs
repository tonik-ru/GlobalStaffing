#region using

using System;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using ActiveUp.Net.Mail;
using ActiveUp.Net.Security;
using SCE.ViaBtc.Common.Interfaces;
using SCE.ViaBtc.Common.Models;

#endregion

namespace SCE.ViaBtc.Common.Services
{
    class EmailService
    {
        private readonly ILogger _logger;
        public EmailService(ILogger logger)
        {
            _logger = logger;
        }

        public string GetEmailCode(EmailConfig srv, DateTime receivedFrom, DateTime receivedTo, string emailsFrom)
        {
            var imapClient = GetImapClient(srv);
            var inboxFolder = "INBOX";
            var inbox = imapClient.SelectMailbox(inboxFolder);
            var filter = $"FROM {emailsFrom}";
            _logger?.LogTrace("Total messages in " + srv.Username + " is " + inbox.MessageCount);
            var msgCount = inbox.MessageCount;

            for (int i = 1; i <= msgCount; i++)
            {
                if (i % 100 == 0)
                    _logger?.LogTrace("Processed " + i + " records (" + (int)(i * 100 / msgCount) + "%)");

                int msgIdx = msgCount + 1 - i;
                var msgHeader = inbox.Fetch.HeaderObject(msgIdx);
                var date = msgHeader.Date;

                if (date.Month < receivedFrom.Month || (date.Month == receivedFrom.Month && date.Day < receivedFrom.Day))
                {
                    _logger?.LogTrace($"Date: {receivedFrom} reached. Other messages will be skipped");
                    break;
                }

                if (date.Month > receivedTo.Month || (date.Month == receivedTo.Month && date.Day > receivedTo.Day))
                    continue;

                if ((date.Month >= receivedFrom.Month || (date.Month == receivedFrom.Month && date.Day >= receivedFrom.Day))
                    && (date.Month <= receivedTo.Month || (date.Month == receivedTo.Month && date.Day <= receivedTo.Day)))
                {
                    if (!CheckHeader(msgHeader, emailsFrom))
                        continue;
                }

                var msg = inbox.Fetch.MessageObject(msgIdx);

                return FindCode(srv, msg);
            }

            return null;
        }

        private bool CheckHeader(Header msgHeader, string emailFrom)
        {
            var from = msgHeader.From.Email;
            if (from != emailFrom && string.Equals(msgHeader.Subject, "[ViaBTC] Email Verification"))
            {
                return false;
            }

            _logger?.LogTrace($"Found message from {msgHeader.Date}");
            string msgId = msgHeader.MessageId;
            return true;
        }

        protected string FindCode(EmailConfig srv, Message msg)
        {
            var rgx = new System.Text.RegularExpressions.Regex(@"<p>.*?(\d{6}).*?<\/p>");
            var m = rgx.Match(msg.BodyHtml.Text);
            return m.Success ? m.Groups[1].Value : null;
        }

        private Imap4Client GetImapClient(EmailConfig srv)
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

        protected bool MyServerCertificateValidationCallback(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors errors)
        {
            return true;
        }
    }
}
