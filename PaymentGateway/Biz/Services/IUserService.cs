using PaymentGateway.Biz.Model;

namespace PaymentGateway.Biz.Services
{
    public interface IUserService
    {
        UserInfo GetUserByApiKey(string apiKey, string methodPath, string ipAddress);
    }
}