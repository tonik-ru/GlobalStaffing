using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using MimeKit;
using SCE.ViaBtc.Common.Interfaces;
using SCE.ViaBtc.Common.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace SCE.ViaBtc.Common.Services.EmailServices
{
    public class OAuth2HotmailEmailService : BaseEmailActiveUpService, IEmailService
    {
        private ImapClient _imapClient;
        protected readonly Action _saveConfig;

        public OAuth2HotmailEmailService(ILogger logger, EmailConfig srv, Action saveConfig) : base(logger, srv)
        {
            _saveConfig = saveConfig;
        }

        private ImapClient Client
        {
            get
            {
                if (_imapClient == null) { _imapClient = GetImapClient(_srv); }
                return _imapClient;
            }
        }

        private ImapClient GetImapClient(EmailConfig srv)
        {
            var tokenProvider = new OutlookTokenProvider();
            string validAccessToken = tokenProvider.GetAccessToken(srv, _saveConfig);

            var imapClient = new ImapClient();

            imapClient.Connect(srv.Server, srv.Port, MailKit.Security.SecureSocketOptions.SslOnConnect);

            var oauth2 = new SaslMechanismOAuth2(srv.Username, validAccessToken);
            imapClient.Authenticate(oauth2);

            return imapClient;
        }

        private static string ParseToken(string base64String)
        {
            var bytes = Convert.FromBase64String(base64String);
            var decoded = Encoding.UTF8.GetString(bytes);
            int index1 = decoded.IndexOf('\x01') + 13;
            var token = decoded.Substring(index1, decoded.Length - index1 - 2);
            return token;
        }

        public void Disconnect()
        {
            _imapClient?.Disconnect(false);
            _imapClient?.Dispose();
            _imapClient = null;
        }

        public string GetEmailCode(DateTime receivedFrom, DateTime receivedTo, IEnumerable<string> emailsFrom, string subject, string codeRegex, CancellationToken cancellationTokenSource)
        {
            var inbox = Client.Inbox;
            inbox.Open(MailKit.FolderAccess.ReadOnly, cancellationTokenSource);
            var msgCount = inbox.Count;
            _logger?.LogTrace("Total messages in " + _srv.Username + " is " + msgCount);

            //var items = inbox.Fetch(0, -1, MessageSummaryItems.Envelope);

            for (int i = 1; i <= msgCount; i++)
            {
                if (cancellationTokenSource.IsCancellationRequested)
                    return null;
                if (i % 100 == 0)
                    _logger?.LogTrace("Processed " + i + " records (" + (int)(i * 100 / msgCount) + "%)");

                int msgIdx = msgCount - i;
                var summary = inbox.Fetch(msgIdx, msgIdx, MessageSummaryItems.UniqueId | MessageSummaryItems.Envelope, cancellationTokenSource);

                var header = summary?.FirstOrDefault();
                if (header == null) continue;

                var date = header.Envelope.Date?.ToLocalTime() ?? DateTime.Now;

                if (date <= receivedFrom)
                {
                    _logger?.LogTrace($"Date: {receivedFrom} reached. Other messages will be skipped");
                    break;
                }

                if (date > receivedTo)
                    continue;

                if (date >= receivedFrom && date <= receivedTo)
                {
                    if (!CheckHeader(header.Envelope, emailsFrom, subject))
                        continue;
                }

                //var msgs = inbox.Search(SearchQuery.HeaderContains("Message-Id", header.Envelope.MessageId));
                var message = inbox.GetMessage(header.UniqueId, cancellationTokenSource);
                if (cancellationTokenSource.IsCancellationRequested)
                    return null;
                return FindCode(message, codeRegex);
            }

            return null;
        }

        private string FindCode(MimeMessage msg, string regex)
        {
            if (msg == null)
                return null;
            var rgx = new System.Text.RegularExpressions.Regex(regex, RegexOptions.IgnoreCase | RegexOptions.Singleline);
            var m = rgx.Match(msg.HtmlBody);
            if (!m.Success) return null;
            LastMessageDate = msg.Date.ToLocalTime().DateTime;
            return m.Groups[1].Value;
        }

        private bool CheckHeader(Envelope envelope, IEnumerable<string> emailFrom, string subject)
        {
            foreach (var from in envelope.From.Select(x=>x.ToString()))
            {
                if (emailFrom.Any(x => from.IndexOf(x.Trim(), StringComparison.InvariantCultureIgnoreCase) >= 0)
                && string.Equals(envelope.Subject, subject, StringComparison.InvariantCultureIgnoreCase))
                {
                    _logger?.LogTrace($"Found message from {envelope.Date}");
                    return true;
                }
            }
            return false;
        }

        public DateTime GetLastEmailDate()
        {
            try
            {
                var inbox = Client.Inbox;
                inbox.Open(MailKit.FolderAccess.ReadOnly);
                var msgCount = inbox.Count;
                if (msgCount == 0)
                    return DateTime.MinValue;
                var summary = inbox.Fetch(msgCount - 1, msgCount - 1, MessageSummaryItems.Envelope);
                var header = summary?.FirstOrDefault();

                if (header == null)
                    return DateTime.MinValue;
                return header.Envelope.Date?.ToLocalTime().DateTime ?? DateTime.MinValue;
            }
            catch (Exception)
            {
                return DateTime.MinValue;
            }
        }

        public void ResetClient()
        {
            var prev = _imapClient;
            _imapClient = null;
            prev?.Dispose();
        }
    }
}
