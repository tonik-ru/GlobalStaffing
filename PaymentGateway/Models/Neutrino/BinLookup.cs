using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Newtonsoft.Json;

namespace PaymentGateway.Models.Neutrino
{
    public class BinLookup
    {
        /// <summary>
        /// The full country name of the issuer
        /// </summary>
        [JsonProperty("country")]
        public string Country { get; set; }

        /// <summary>
        /// The city of the customers IP (if detectable)
        /// </summary>
        [JsonProperty("ipCity")]
        public string IpCity { get; set; }

        /// <summary>
        /// True if the customers IP country matches the BIN country
        /// </summary>
        [JsonProperty("ipMatchesBin")]
        public bool IpMatchesBin { get; set; }

        /// <summary>
        /// The card type, will always be one of: DEBIT, CREDIT, CHARGE CARD
        /// </summary>
        [JsonProperty("cardType")]
        public string CardType { get; set; }
        /// <summary>
        /// The card category. There are many different card categories the most common card categories are: CLASSIC, BUSINESS, CORPORATE, PLATINUM, PREPAID
        /// </summary>
        [JsonProperty("cardCategory")]
        public string CardCategory { get; set; }

        /// <summary>
        /// The ISO 2-letter country code of the customers IP
        /// </summary>
        [JsonProperty("ipCountryCode")]
        public string IpCountryCode { get; set; }

        /// <summary>
        /// The country of the customers IP
        /// </summary>
        [JsonProperty("ipCountry")]
        public string IpCountry { get; set; }

        /// <summary>
        /// The card issuer
        /// </summary>
        [JsonProperty("issuer")]
        public string Issuer { get; set; }
        /// <summary>
        /// True if the customers IP is listed on one of our blocklists, see the <a href="http://www.neutrinoapi.com/api/ip-blocklist/">IP Blocklist API</a>
        /// </summary>
        [JsonProperty("ipBlocklisted")]
        public bool IpBlocklisted { get; set; }

        /// <summary>
        /// Is this a valid BIN or IIN number
        /// </summary>
        [JsonProperty("valid")]
        public bool Valid { get; set; }

        /// <summary>
        /// Is this a commercial/business use card
        /// </summary>
        [JsonProperty("isCommercial")]
        public bool IsCommercial { get; set; }        
        
        /// <summary>
        /// Is this a valid BIN or IIN number
        /// </summary>
        [JsonProperty("isPrepaid")]
        public bool IsPrepaid { get; set; }

        /// <summary>
        /// An array of strings indicating which blocklists this IP is listed on
        /// </summary>
        [JsonProperty("ipBlocklists")]
        public List<string> IpBlocklists { get; set; }

        /// <summary>
        /// The card issuers website
        /// </summary>
        [JsonProperty("issuerWebsite")]
        public string IssuerWebsite { get; set; }

        /// <summary>
        /// The ISO 2-letter country code of the issuer
        /// </summary>
        [JsonProperty("countryCode")]
        public string CountryCode { get; set; }

        /// <summary>
        /// The region of the customers IP (if detectable)
        /// </summary>
        [JsonProperty("ipRegion")]
        public string IpRegion { get; set; }

        /// <summary>
        /// The card brand (e.g. Visa or Mastercard)
        /// </summary>
        [JsonProperty("cardBrand")]
        public string CardBrand { get; set; }

        /// <summary>
        /// The card issuers phone number
        /// </summary>
        [JsonProperty("issuerPhone")]
        public string IssuerPhone { get; set; }

        /// <summary>
        /// The ISO 3-letter country code of the issuer
        /// </summary>
        [JsonProperty("countryCode3")]
        public string CountryCode3 { get; set; }

        /// <summary>
        /// ISO 4217 currency code associated with the country of the issuer
        /// </summary>
        [JsonProperty("currencyCode")]
        public string CurrencyCode { get; set; }

        /// <summary>
        /// The ISO 3-letter country code of the customers IP
        /// </summary>
        [JsonProperty("ipCountryCode3")]
        public string IpCountryCode3 { get; set; }
    }
}