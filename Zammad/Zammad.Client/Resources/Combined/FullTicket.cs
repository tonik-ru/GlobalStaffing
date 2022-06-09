using System.Collections.Generic;
using Zammad.Client.Core.Internal;

namespace Zammad.Client.Resources.Combined
{
    public class FullTicket : Ticket
    {
        public IEnumerable<TicketArticle> Articles { get; set; }

        public static FullTicket CopyTicket(Ticket ticket)
        {
            var newTicket = new FullTicket();
            TypeUtility.CopyProperties(ticket, newTicket);
            return newTicket;
        }        
    }
}
