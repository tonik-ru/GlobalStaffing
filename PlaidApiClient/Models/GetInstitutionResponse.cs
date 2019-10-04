using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PlaidApiClient.Models
{
    public class Credential
    {
        public string label { get; set; }
        public string name { get; set; }
        public string type { get; set; }
    }

    public class Institution
    {
        public List<string> country_codes { get; set; }
        public List<Credential> credentials { get; set; }
        public bool has_mfa { get; set; }
        public string input_spec { get; set; }
        public string institution_id { get; set; }
        public List<string> mfa { get; set; }
        public string mfa_code_type { get; set; }
        public string name { get; set; }
        public List<string> products { get; set; }
        public List<string> routing_numbers { get; set; }
    }

    public class GetInstitutionResponse
    {
        public Institution institution { get; set; }
        public string request_id { get; set; }
    }
}