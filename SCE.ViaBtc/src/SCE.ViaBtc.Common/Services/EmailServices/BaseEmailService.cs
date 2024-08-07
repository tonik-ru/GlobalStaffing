using ActiveUp.Net.Mail;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using SCE.ViaBtc.Common.Interfaces;
using SCE.ViaBtc.Common.Models;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;


namespace SCE.ViaBtc.Common.Services.EmailServices
{
    public abstract class BaseEmailService
    {
        protected readonly ILogger _logger;
        protected readonly EmailConfig _srv;

        protected BaseEmailService(ILogger logger, EmailConfig srv)
        {
            _logger = logger;
            _srv = srv;
        }

        public DateTime LastMessageDate { get; set; }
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

        protected DateTime ExtractDate(Header header)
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

        protected bool CheckHeader(Header msgHeader, IEnumerable<string> emailFrom, string subject, out string msgId)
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

        protected bool MyServerCertificateValidationCallback(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors errors)
        {
            return true;
        }
    }
}
