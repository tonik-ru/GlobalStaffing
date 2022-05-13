using Asana.Api.Interfaces;

namespace Asana.Api.Models.DTO
{
    public class AsanaResponse<T> : ResponseBase, IAsanaResponse<T>
    {
        public T Data { get; set; }
    }
}
