namespace Asana.Api.Interfaces
{
    public interface IAsanaRequest<T>
    {
        T data { get; set; }
    }
}
