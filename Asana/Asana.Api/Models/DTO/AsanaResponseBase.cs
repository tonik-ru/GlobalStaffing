using Asana.Api.Interfaces;
using System.Collections.Generic;

namespace Asana.Api.Models.DTO
{
    public class ResponseBase : IAsanaBaseResponse
    {
        public IEnumerable<AsanaError> errors { get; set; }
        public AsanaNextPage next_page { get; set; }
    }
}
