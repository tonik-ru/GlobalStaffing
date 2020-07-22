using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RightSignatureApi.Model;

namespace RightSignatureApi
{
    public class SendDocumentBuilder
    {
        private SendDocumentRequest request;
        private ReusableTemplate template;
        private Role lastAddedRole;
        public Role LastAddedRole { get { return lastAddedRole; } }

        public SendDocumentBuilder(SendDocumentRequest r, ReusableTemplate template)
        {
            request = r;
            this.template = template;
        }

        public SendDocumentBuilder(SendDocumentRequest r) : this(r, null)
        {

        }

        public SendDocumentBuilder AddRole(string name, string signerName, string signerEmail = "ru.antondrozdov+seller@gmail.com", string message = null, bool isSender = false)
        {
            request.Roles.Add(new Role { Name = name, SignerName = signerName, SignerEmail = signerEmail, IsSender = isSender, Message = message });
            return this;
        }

        public SendDocumentBuilder AddMergeFieldById(string id, object value)
        {
            string strVal = Convert.ToString(value);
            if (value is DateTime)
                strVal = $"{value:yyyy-MM-dd}";
            request.MergeFieldValues.Add(new MergeField(id, strVal));

            return this;
        }

        public SendDocumentBuilder AddFieldByName(string name, object value)
        {
            if (template == null)
                throw new ApplicationException("ReusableTemplate is not set");

            var mf = template.MergeFieldComponents.FirstOrDefault(x => x.Name.ToLower() == name.ToLower());

            if (name == "SignerEmail")
            {
                if (lastAddedRole == null && mf == null)
                {
                    string roles = string.Join(",", template.Roles.Select(x => x.Name));
                    throw new ApplicationException($"Merge field {name} not found. If this is a Role field, add one of {roles} first");
                }
                else
                {
                    //if (name == "SignerName")
                    //    lastAddedRole.SignerName = Convert.ToString(value);
                    if (name == "SignerEmail")
                        lastAddedRole.SignerEmail = Convert.ToString(value);
                    return null;
                }
            }

            var role = template.Roles.Where(x => x.Name.ToLower() == name.ToLower()).FirstOrDefault();
            if (role != null)
            {
                lastAddedRole = new Role { Name = name, SignerName = Convert.ToString(value) };
                request.Roles.Add(lastAddedRole);
                return null;
            }

            if (mf == null)
                throw new ApplicationException($"Field with name '{name}' not found");

            SendDocumentBuilder output = null;

            foreach (MergeFieldComponent f in template.MergeFieldComponents.Where(x => x.Name.ToLower() == name.ToLower())) {
                output = AddMergeFieldById(f.Id, value);
            }

            return output;
        }

        public SendDocumentRequest Build()
        {
            return request;
        }
    }
}