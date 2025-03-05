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

        protected bool MyServerCertificateValidationCallback(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors errors)
        {
            return true;
        }
    }
}
