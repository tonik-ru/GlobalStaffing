using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.UI.WebControls;

namespace SCE.ViaBtc.Common.Models.Antpool
{
    public class PagedDataResponse<T> : ItemsDataResponse<T>
    {
        public int pageNum { get; set; }
        public int pageSize { get; set; }
        public int total { get; set; }
        public int pages { get; set; }
        public List<T> list { get; set; }
        public List<T> ItemList => items ?? list;
    }
}
