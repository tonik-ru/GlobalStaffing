using System.Collections.Generic;

namespace SumSub.Models
{
    public class RequiredIdDocsStatus
    {
        public IdentityDoc IDENTITY { get; set; }
        public IdentityDoc SELFIE { get; set; }
        public IdentityDoc PROOF_OF_RESIDENCE { get; set; }
        public IdentityDoc APPLICANT_DATA { get; set; }
        public IdentityDoc QUESTIONNAIRE { get; set; }
        public IdentityDoc IDENTITY2 { get; set; }
        public IdentityDoc IDENTITY3 { get; set; }
        public IdentityDoc IDENTITY4 { get; set; }
        public IdentityDoc SELFIE2 { get; set; }
        public IdentityDoc PROOF_OF_RESIDENCE2 { get; set; }
        public IdentityDoc PAYMENT_METHODS { get; set; }
        public IdentityDoc INVESTABILITY { get; set; }
        public IdentityDoc PROOF_OF_PAYMENT { get; set; }
        public IdentityDoc E_SIGN { get; set; }
        public IdentityDoc COMPANY { get; set; }

        public Dictionary<string, IdentityDoc> AllDocs() {
            var output = new Dictionary<string, IdentityDoc>();
            if (IDENTITY != null)
                output.Add("Identity", IDENTITY);
            if (IDENTITY2 != null)
                output.Add("Identity2", IDENTITY2);
            if (IDENTITY3 != null)
                output.Add("Identity3", IDENTITY3);
            if (IDENTITY4 != null)
                output.Add("Identity4", IDENTITY4);
            if (SELFIE != null)
                output.Add("Selfie", SELFIE);
            if (SELFIE2 != null)
                output.Add("Selfie2", SELFIE2);
            if (PROOF_OF_RESIDENCE != null)
                output.Add("Proof", PROOF_OF_RESIDENCE);
            if (PROOF_OF_RESIDENCE2 != null)
                output.Add("Proof2", PROOF_OF_RESIDENCE2);
            if (APPLICANT_DATA != null)
                output.Add("Additional", APPLICANT_DATA);
            if (QUESTIONNAIRE != null)
                output.Add("Questionaire", QUESTIONNAIRE);
            if (PAYMENT_METHODS != null)
                output.Add("Payments", PAYMENT_METHODS);
            if (INVESTABILITY != null)
                output.Add("Invest", INVESTABILITY);
            if (PROOF_OF_PAYMENT != null)
                output.Add("Invoice", PROOF_OF_PAYMENT);
            if (E_SIGN != null)
                output.Add("Signature", E_SIGN);
            if (COMPANY != null)
                output.Add("Corporate", COMPANY);

            return output;
        }

    }

    public class IdentityDoc
    {
        public ReviewResult reviewResult { get; set; }
        public string country { get; set; }
        public string idDocType { get; set; }
        public int[] imageIds { get; set; }
        public Dictionary<string, ReviewResult> imageReviewResults { get; set; }
    }
}