using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RightSignatureApi.Model
{
    public class SendDocumentResponse
    {
        public DocumentId Document { get; set; }
    }

    public class DocumentId
    {
        public string Id { get; set; }
    }
}
