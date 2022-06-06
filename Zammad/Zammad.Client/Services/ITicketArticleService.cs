using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Zammad.Client.Resources;

namespace Zammad.Client.Services
{
    public interface ITicketArticleService
    {
        IList<TicketArticle> GetTicketArticleList();
        IList<TicketArticle> GetTicketArticleList(int page, int count);
        IList<TicketArticle> GetTicketArticleListForTicket(int ticketId);
        TicketArticle GetTicketArticle(int id);
        TicketArticle CreateTicketArticle(TicketArticle article);
        Stream GetTicketArticleAttachment(int ticketId, int articleId, int id);

        Task<IList<TicketArticle>> GetTicketArticleListAsync();
        Task<IList<TicketArticle>> GetTicketArticleListAsync(int page, int count);
        Task<IList<TicketArticle>> GetTicketArticleListForTicketAsync(int ticketId);
        Task<TicketArticle> GetTicketArticleAsync(int id);
        Task<TicketArticle> CreateTicketArticleAsync(TicketArticle article);
        Task<Stream> GetTicketArticleAttachmentAsync(int ticketId, int articleId, int id);
    }
}
