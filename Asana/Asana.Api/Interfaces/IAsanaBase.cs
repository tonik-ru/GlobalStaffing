namespace Asana.Api.Interfaces
{
    public interface IAsanaBase
    {
        string gid { get; }
        string name { get; }
        string resource_type { get; }
    }
}
