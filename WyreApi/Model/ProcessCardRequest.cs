using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public partial class ProcessCardRequest
    {
        public DebitCard DebitCard { get; set; }
        public string ReservationId { get; set; }
        public bool Trigger3ds { get; set; }
        public double Amount { get; set; }
        public string SourceCurrency { get; set; }
        public string DestCurrency { get; set; }
        public string Dest { get; set; }
        public string ReferrerAccountId { get; set; }
        public string GivenName { get; set; }
        public string FamilyName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string IpAddress { get; set; }
        public Address Address { get; set; }
    }

    public partial class Address
    {
        public string Street1 { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string PostalCode { get; set; }
        public string Country { get; set; }
    }

    public partial class DebitCard
    {
        public string Number { get; set; }
        public string Year { get; set; }
        public string Month { get; set; }
        public string Cvv { get; set; }
    }

    public partial class ProcessCardResponse
    {
        public string Id { get; set; }
        public long CreatedAt { get; set; }
        public string Owner { get; set; }
        public string Status { get; set; }
        public object TransferId { get; set; }
        public double SourceAmount { get; set; }
        public string SourceCurrency { get; set; }
        public string DestCurrency { get; set; }
        public string Dest { get; set; }
        public string WalletType { get; set; }
        public string Email { get; set; }
        public object ErrorMessage { get; set; }
        public string AccountId { get; set; }
        public string PaymentMethodName { get; set; }
    }
}
