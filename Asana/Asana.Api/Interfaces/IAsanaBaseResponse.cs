using Asana.Api.Models.DTO;
using System.Collections.Generic;

namespace Asana.Api.Interfaces
{
    public interface IAsanaBaseResponse
    {
        IEnumerable<AsanaError> errors { get; }
        AsanaNextPage next_page { get; }
    }
}
