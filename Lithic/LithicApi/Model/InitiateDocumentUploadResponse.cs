using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicApi.Model
{
    public class AccountHolderDocumentInfo
    {
        public string AccountToken { get; set; }
        public string DocumentType { get; set; }
        public List<RequiredDocumentUpload> RequiredDocumentUploads { get; set; }
        public string Token { get; set; }
    }

    public class RequiredDocumentUpload
    {
        public string ImageType { get; set; }
        public string Status { get; set; }
        public List<string> StatusReasons { get; set; }
        public string UploadUrl { get; set; }
    }
}
