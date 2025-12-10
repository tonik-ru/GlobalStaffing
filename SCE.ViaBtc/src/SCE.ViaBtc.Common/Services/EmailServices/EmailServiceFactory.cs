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
using SCE.ViaBtc.Common.Services.EmailServices;

#endregion

namespace SCE.ViaBtc.Common.Services
{
    public class EmailServiceFactory
    {
        public static IEmailService CreateEmailService(ILogger logger, EmailConfig srv, Action saveConfig)
        {
            if (srv.ServerType == Enums.ServerType.IMAP)
                return new ImapEmailService(logger, srv);
            else if (srv.ServerType == Enums.ServerType.POP)
                return new PopEmailService(logger, srv);
            else if (srv.ServerType == Enums.ServerType.OAUTH2IMAP)
                return new OAuth2HotmailEmailService(logger, srv, saveConfig);
            throw new ArgumentException("Unknown server type");
        }
    }
}
