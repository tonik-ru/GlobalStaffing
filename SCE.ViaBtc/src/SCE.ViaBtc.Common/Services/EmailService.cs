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
        private readonly Imap4Client _imapClient;
        private readonly EmailConfig _srv;
        private const string inboxFolder = "INBOX";

        public DateTime LastMessageDate { get; set; }

        public EmailService(ILogger logger, EmailConfig srv)
        {
            _logger = logger;
            _imapClient = GetImapClient(srv);
            _srv = srv;
        }

        public DateTime GetLatEmailDate()
        {
            try
            {
                var inbox = _imapClient.SelectMailbox(inboxFolder);
                var msgCount = inbox.MessageCount;
                if (msgCount == 0)
                    return DateTime.MinValue;
                var msgHeader = inbox.Fetch.HeaderObject(msgCount);
                return ConvertFromDateString(msgHeader.DateString);
            }
            catch (Exception)
            {
                return DateTime.MinValue;
            }
        }

        public void Disconnect()
        {
            _imapClient.Disconnect();
        }

        public string GetEmailCode(DateTime receivedFrom, DateTime receivedTo, string emailsFrom)
        {
            var inbox = _imapClient.SelectMailbox(inboxFolder);
            var msgCount = inbox.MessageCount;
            _logger?.LogTrace("Total messages in " + _srv.Username + " is " + msgCount);

            for (int i = 1; i <= msgCount; i++)
            {
                if (i % 100 == 0)
                    _logger?.LogTrace("Processed " + i + " records (" + (int)(i * 100 / msgCount) + "%)");

                int msgIdx = msgCount + 1 - i;
                var msgHeader = inbox.Fetch.HeaderObject(msgIdx);
                var date = ConvertFromDateString(msgHeader.DateString);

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
                    if (!CheckHeader(msgHeader, emailsFrom, out msgID))
                        continue;
                }

                var msgc = inbox.SearchParse($"HEADER \"MESSAGE-ID\" \"{msgID}\"");
                //var msg = inbox.Fetch.MessageObject(msgIdx);

                return FindCode(msgc.Count > 0 ? msgc[0] : null);
            }

            return null;
        }

        private DateTime ConvertFromDateString(string dateString)
        {
            return DateTime.ParseExact(dateString, "ddd, d MMM yyyy HH:mm:ss zzzz", System.Globalization.CultureInfo.InvariantCulture);
        }

        private bool CheckHeader(Header msgHeader, string emailFrom, out string msgId)
        {
            msgId = null;
            var from = msgHeader.From.Email;
            if (from != emailFrom && string.Equals(msgHeader.Subject, "[ViaBTC] Email Verification"))
            {
                return false;
            }

            _logger?.LogTrace($"Found message from {msgHeader.DateString}");
            msgId = msgHeader.MessageId;
            return true;
        }

        protected string FindCode(Message msg)
        {
            if (msg == null)
                return null;
            var rgx = new System.Text.RegularExpressions.Regex(@"<p>.*?(\d{6}).*?<\/p>");
            var m = rgx.Match(msg.BodyHtml.Text);
            if (!m.Success) return null;
            LastMessageDate = ConvertFromDateString(msg.DateString);
            return m.Groups[1].Value;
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
