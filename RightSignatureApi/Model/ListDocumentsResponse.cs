using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RightSignatureApi.Model
{
    public class ListDocumentsResponse
    {
        public List<Document> Documents { get; set; }
        public Meta Meta { get; set; }
    }
}
