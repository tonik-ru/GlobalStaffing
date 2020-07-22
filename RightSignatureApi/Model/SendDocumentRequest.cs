using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RightSignatureApi.Model
{
    public class MergeField
    {
        public string Id { get; set; }
        public string Value { get; set; }
        public MergeField(string id, string value)
        {
            this.Id = id;
            this.Value = value;
        }
    }

    public class Recipient
    {
        public string Name { get; set; }
        public string SignerEmail { get; set; }
        public string SignerName{ get; set; }
        public bool SignerOmitted { get; set; }
        public bool? IsSender { get; set; }
        public string Message { get; set; }

        public Recipient(string roleName, string name, string email)
        {
            this.Name = roleName;
            this.SignerName = name;
            this.SignerEmail = email;
        }
    }

    public class SendDocumentRequest
    {
        public string Name { get; set; }
        public string[] SharedWith { get; set; }
        public string Message { get; set; }
        public string RedirectUrl { get; set; }
        public string CallbackUrl { get; set; }
        public List<MergeField> MergeFieldValues { get; set; } = new List<MergeField>();
        public List<Role> Roles { get; set; } = new List<Role>();
        public int ExpiresIn { get; set; }
        public string Pin { get; set; }
    }
}
