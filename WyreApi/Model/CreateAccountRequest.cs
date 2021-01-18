using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public class CreateAccountRequest
    {
        public string Type { get; set; } = "INDIVIDUAL";
        public string Country { get; set; }
        public List<FieldValue> ProfileFields { get; set; }
        public string ReferrerAccountId { get; set; }
        public bool Subaccount { get; set; }
        public bool DisableEmail { get; set; }
    }

    public class AddressDto
    {
        public string Street1 { get; set; }
        public string Street2 { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string PostalCode { get; set; }
        public string Country { get; set; }
    }

    public class FieldValue
    {
        public string FieldId { get; set; }
    }

    public class StringFieldValue : FieldValue
    {
        public string Value { get; set; }

        public StringFieldValue(string fieldId, string value)
        {
            this.FieldId = fieldId;
            this.Value = value;
        }
    }
    public class AddressFieldValue : FieldValue
    {
        public AddressDto Value { get; set; }
    }

    public class FieldValueResult
    {
        public string FieldType { get; set; }
        public string Note { get; set; }
        public string Status { get; set; }
        public string FieldId { get; set; }
    }

    public class StringFieldValueResult : FieldValueResult
    {
        public string Value { get; set; }
    }
    public class AddressFieldValueResult : FieldValueResult
    {
        public AddressDto Value { get; set; }
    }
    public class DocumentFieldValueResult : FieldValueResult
    {
        public object Value { get; set; }
    }

    public class EmptyFieldValueResult : FieldValueResult
    {
    }

    public class AccountInfo
    {
        public string Id { get; set; }
        public string Srn { get; set; }
        public string Status { get; set; }
        public string Type { get; set; }
        public string Country { get; set; }
        [JsonConverter(typeof(UnixDateTimeConverter))]
        public DateTime CreatedAt { get; set; }
        public Dictionary<string, string> DepositAddresses { get; set; }
        public Dictionary<string, decimal> TotalBalances { get; set; }
        public Dictionary<string, decimal> AvailableBalances { get; set; }
        public List<FieldValueResult> ProfileFields { get; set; }
    }
}