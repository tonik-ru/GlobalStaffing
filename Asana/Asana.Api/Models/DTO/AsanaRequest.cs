using Asana.Api.Interfaces;

namespace Asana.Api.Models.DTO
{
    public class AsanaRequest<T> : IAsanaRequest<T>
    {
        public T data { get; set; }
    }
}
