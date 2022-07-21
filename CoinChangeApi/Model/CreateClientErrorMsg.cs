using System.Collections.Generic;


namespace CoinChangeApi.Model
{
    public class CreateClientErrorMsg
    {
        public string field_name;
        public List<ErrorDetail> error_details;
    }
}
