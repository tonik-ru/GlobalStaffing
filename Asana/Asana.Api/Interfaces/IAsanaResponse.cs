namespace Asana.Api.Interfaces
{
    public interface IAsanaResponse<out T> : IAsanaBaseResponse
    {
        T Data { get; }
    }
}
