using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Antpool
{
    public class ItemsDataResponse<T>
    {
        public List<T> items { get; set; }
    }
}
