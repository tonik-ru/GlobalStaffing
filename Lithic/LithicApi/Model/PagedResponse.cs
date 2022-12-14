using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicApi.Model
{
    public interface IPagedResponse
    {
        int Page { get; set; }
        int TotalEntries { get; set; }
        int TotalPages { get; set; }
    }

    public interface IPagedResponse<T> : IPagedResponse
    {
        //int Page { get; set; }
        //int TotalEntries { get; set; }
        //int TotalPages { get; set; }
        List<T>  Data { get; set; }
    }

    public class PagedResponse<T> : IPagedResponse<T>
    {
        public int Page { get; set; }
        public int TotalEntries { get; set; }
        public int TotalPages { get; set; }

        public List<T> Data { get; set; }
    }
}
