using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RightSignatureApi.Model
{
    public partial class GetReusableTemplatesResponse
    {
        public List<ReusableTemplate> ReusableTemplates { get; set; }
        public Meta Meta { get; set; }
    }

    public partial class Meta
    {
        public long TotalPages { get; set; }
    }

    public partial class Creator
    {
        public string Name { get; set; }
        public string Email { get; set; }
    }
}