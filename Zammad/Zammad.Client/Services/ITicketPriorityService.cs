using System.Collections.Generic;
using System.Threading.Tasks;
using Zammad.Client.Resources;

namespace Zammad.Client.Services
{
    public interface ITicketPriorityService
    {
        IList<TicketPriority> GetTicketPriorityList();
        IList<TicketPriority> GetTicketPriorityList(int page, int count);
        TicketPriority GetTicketPriority(int id);
        TicketPriority CreateTicketPriority(TicketPriority priority);
        TicketPriority UpdateTicketPriority(int id, TicketPriority priority);
        bool DeleteTicketPriority(int id);

        Task<IList<TicketPriority>> GetTicketPriorityListAsync();
        Task<IList<TicketPriority>> GetTicketPriorityListAsync(int page, int count);
        Task<TicketPriority> GetTicketPriorityAsync(int id);
        Task<TicketPriority> CreateTicketPriorityAsync(TicketPriority priority);
        Task<TicketPriority> UpdateTicketPriorityAsync(int id, TicketPriority priority);
        Task<bool> DeleteTicketPriorityAsync(int id);
    }
}
