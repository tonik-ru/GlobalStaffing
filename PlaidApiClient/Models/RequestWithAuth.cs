using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PlaidApiClient.Models
{
    public interface IRequestWithAuth
    {
        string client_id { get; set; }
        string secret { get; set; }
    }
    public class RequestWithAuth : IRequestWithAuth
    {
        public string client_id { get; set; }
        public string secret { get; set; }
    }

    public static class RequestExtensions
    {
        public static T AddAuth<T>(this T req, ApiClient apiClient) where T: IRequestWithAuth
        {
            apiClient.AddAuth(req);
            return req;
        }
    }
}
