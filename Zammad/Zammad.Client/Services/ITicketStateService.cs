using System.Collections.Generic;
using System.Threading.Tasks;
using Zammad.Client.Resources;

namespace Zammad.Client.Services
{
    public interface ITicketStateService
    {
        IList<TicketState> GetTicketStateList();
        IList<TicketState> GetTicketStateList(int page, int count);
        TicketState GetTicketState(int id);
        TicketState CreateTicketState(TicketState priority);
        TicketState UpdateTicketState(int id, TicketState priority);
        bool DeleteTicketState(int id);

        Task<IList<TicketState>> GetTicketStateListAsync();
        Task<IList<TicketState>> GetTicketStateListAsync(int page, int count);
        Task<TicketState> GetTicketStateAsync(int id);
        Task<TicketState> CreateTicketStateAsync(TicketState priority);
        Task<TicketState> UpdateTicketStateAsync(int id, TicketState priority);
        Task<bool> DeleteTicketStateAsync(int id);
    }
}
