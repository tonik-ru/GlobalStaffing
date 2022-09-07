using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicApi.Model
{
    public class BusinessEntityObject
    {
        public AddressObject Address { get; set; }
        public string dba_business_name { get; set; }
        public string government_id { get; set; }
        public string legal_business_name { get; set; }
        public string parent_company { get; set; }
        public List<string> phone_numbers { get; set; }
    }

    public class BeneficialOwnerIndividualsObject
    {
        public AddressObject Address { get; set; }
        public DateTime dob { get; set; }
        public string email { get; set; }
        public string first_name { get; set; }
        public string government_id { get; set; }
        public string last_name { get; set; }
        public string phone_number { get; set; }
    }


    public class CreateAccountHolderKYBRequest
    {
        public BusinessEntityObject business_entity { get; set; }
        public List<BusinessEntityObject> beneficial_owner_entities { get; set; }
        public List<BeneficialOwnerIndividualsObject> beneficial_owner_individuals { get; set; }
        public BeneficialOwnerIndividualsObject control_person { get; set; }

        public DateTime kyb_passed_timestamp { get; set; }
        public string nature_of_business { get; set; }
        public DateTime tos_timestamp { get; set; }
        public string website_url { get; set; }
        public KybWorkflowType workflow { get; set; }
    }

    public class CreateAccountHolderKYCRequest
    {
        public BeneficialOwnerIndividualsObject individual { get; set; }
        public DateTime kyc_passed_timestamp { get; set; }  
        public DateTime tos_timestamp { get; set; }
        public KycWorkflowType workflow { get; set; }
    }
}