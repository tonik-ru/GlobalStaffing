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

namespace SCE.ViaBtc.Common.Services
{
    public class EmailService
    {
        private readonly ILogger _logger;
        private Imap4Client _imapClient;
        private readonly EmailConfig _srv;
        private const string inboxFolder = "INBOX";

        public DateTime LastMessageDate { get; set; }

        public EmailService(ILogger logger, EmailConfig srv)
        {
            _logger = logger;
            _srv = srv;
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

        private DateTime ExtractDate(Header header)
        {
            string[] formats = { "ddd, dd MMM yyyy HH:mm:ss zzz", "ddd, dd MMM yyyy HH:mm:ss 'GMT'", "ddd, d MMM yyyy HH:mm:ss zzzz", "ddd, d MMM yyyy HH:mm:ss zzz (UTC)" };

            if (DateTime.TryParseExact(header.DateString, formats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var result))
            {
                return result;
            }
            else
            {
                string pattern = @"(\w{3}, \d{2} \w{3} \d{4} \d{2}:\d{2}:\d{2} [+-]?\w{3,4})";
                Match match = Regex.Match(header.DateString, pattern);
                if (match.Success)
                {
                    string dateString = match.Groups[1].Value;
                    if (DateTime.TryParseExact(dateString, formats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out result))
                    {
                        return result;
                    }
                }
                return header.Date.ToLocalTime();
            }
        }

        private bool CheckHeader(Header msgHeader, IEnumerable<string> emailFrom, string subject, out string msgId)
        {
            msgId = null;
            var from = msgHeader.From.Email;
            if (!emailFrom.Any(x => from.IndexOf(x.Trim(), StringComparison.InvariantCultureIgnoreCase) >= 0)
                || !string.Equals(msgHeader.Subject, subject, StringComparison.InvariantCultureIgnoreCase))
            {
                return false;
            }

            _logger?.LogTrace($"Found message from {ExtractDate(msgHeader)} ({msgHeader.DateString})");
            msgId = msgHeader.MessageId;
            return true;
        }

        protected string FindCode(Message msg, string regex)
        {
            if (msg == null)
                return null;
            var rgx = new System.Text.RegularExpressions.Regex(regex, RegexOptions.IgnoreCase | RegexOptions.Singleline);
            var m = rgx.Match(msg.BodyHtml.Text);
            if (!m.Success) return null;
            LastMessageDate = ExtractDate(msg);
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
