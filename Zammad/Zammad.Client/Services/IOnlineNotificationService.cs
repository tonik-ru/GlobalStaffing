using System.Collections.Generic;
using System.Threading.Tasks;
using Zammad.Client.Resources;

namespace Zammad.Client.Services
{
    public interface IOnlineNotificationService
    {
        IList<OnlineNotification> GetOnlineNotificationList();
        IList<OnlineNotification> GetOnlineNotificationList(int page, int count);
        OnlineNotification GetOnlineNotification(int id);
        OnlineNotification CreateOnlineNotification(OnlineNotification notification);
        OnlineNotification UpdateOnlineNotification(int id, OnlineNotification notification);
        bool DeleteOnlineNotification(int id);
        bool MarkAllAsRead();

        Task<IList<OnlineNotification>> GetOnlineNotificationListAsync();
        Task<IList<OnlineNotification>> GetOnlineNotificationListAsync(int page, int count);
        Task<OnlineNotification> GetOnlineNotificationAsync(int id);
        Task<OnlineNotification> CreateOnlineNotificationAsync(OnlineNotification notification);
        Task<OnlineNotification> UpdateOnlineNotificationAsync(int id, OnlineNotification notification);
        Task<bool> DeleteOnlineNotificationAsync(int id);
        Task<bool> MarkAllAsReadAsync();
    }
}
