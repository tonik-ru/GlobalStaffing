using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Emcd
{
    public class GetPersonalAddressResponse : BaseResponse
    {
        public PersonalAddressResponse[] addresses { get; set; }
    }

    public class PersonalAddressResponse : BaseResponse
    {
        public string address_personal_uuid { get; set; }
        public string address { get; set; }
        public string user_uuid { get; set; }
        public string network { get; set; }
        public decimal min_payout { get; set; }
        public bool is_disabled { get; set; }
        public DateTime address_updated_at { get; set; }
        public DateTime updated_at { get; set; }
        public DateTime created_at { get; set; }
    }

}
