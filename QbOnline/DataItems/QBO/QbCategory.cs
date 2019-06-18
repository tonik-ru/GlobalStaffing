using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QbOnline.DataItems.QBO
{
    public class QbCategory
    {
        public string FullyQualifiedName { get; set; }
        public string Name { get; set; }
        public string Id { get; set; }

        public override string ToString()
        {
            return !string.IsNullOrEmpty(FullyQualifiedName) ? FullyQualifiedName.Replace(":", " / ") : Name;
        }
    }
}
