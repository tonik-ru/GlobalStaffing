using System;
using System.Collections.Generic;
using Zammad.Client.Core;
using Zammad.Client.Resources;
using Zammad.Client.Resources.Combined;

namespace Zammad.Client
{
    public class FluentClient : ZammadClient
    {
        private TicketClient _ticketClient;
        public FluentClient(ZammadAccount account)
            : base(account)
        {
            _ticketClient = account.CreateTicketClient();
        }

        public IList<FullTicket> GetFullTickets(TicketStatus status, int limit)
        {
            var tickets = _ticketClient.SearchTicket($"state.name:{status}", limit);
            var fullTickets = ConvertTicketsToFullTickets(tickets);
            AddArticlesForTickets(fullTickets);
            return fullTickets;
        }

        public IList<FullTicket> GetFullTickets(int ticketNumber)
        {
            var tickets = _ticketClient.SearchTicket($"number:{ticketNumber}", 1);
            var fullTickets = ConvertTicketsToFullTickets(tickets);
            AddArticlesForTickets(fullTickets);
            return fullTickets;
        }
        public IList<FullTicket> GetFullTickets(DateTime from, DateTime to, int limit)
        {
            var tickets = _ticketClient.SearchTicket($"created_at:[{from:yyyy-MM-dd} TO {to:yyyy-MM-dd}]", limit);
            var fullTickets = ConvertTicketsToFullTickets(tickets);
            AddArticlesForTickets(fullTickets);
            return fullTickets;
        }

        public IList<FullTicket> GetFullTickets(DateTime from, DateTime to, TicketStatus status, int limit)
        {
            var tickets = _ticketClient.SearchTicket($"created_at:[{from:yyyy-MM-dd} TO {to:yyyy-MM-dd}] AND state.name:{status}", limit);
            var fullTickets = ConvertTicketsToFullTickets(tickets);
            AddArticlesForTickets(fullTickets);
            return fullTickets;
        }

        public IList<FullTicket> GetFullTickets(string query, int limit)
        {
            var tickets = _ticketClient.SearchTicket(query, limit);
            var fullTickets = ConvertTicketsToFullTickets(tickets);
            AddArticlesForTickets(fullTickets);
            return fullTickets;
        }

        private List<FullTicket> ConvertTicketsToFullTickets(IList<Ticket> tickets)
        {
            var fullTickets = new List<FullTicket>();

            if (tickets != null)
                foreach (var ticket in tickets)
                    fullTickets.Add(FullTicket.CopyTicket(ticket));

            return fullTickets;
        }

        private void AddArticlesForTickets(IEnumerable<FullTicket> tickets)
        {
            foreach (var ticket in tickets)
            {
                var articles = _ticketClient.GetTicketArticleListForTicket(ticket.Id);
                ticket.Articles = articles;
            }
        }

        public Ticket UpdateTicketStatus(int ticketId, int ticketState)
        {
            var ticket = _ticketClient.GetTicket(ticketId);
            ticket.StateId = ticketState;
            return _ticketClient.UpdateTicket(ticketId, ticket);
        }
    }

    public enum TicketStatus
    {
        @new,
        Open,
        Closed
    }
}
