using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RightSignatureApi.Model
{
    public class GetDocumentResponse
    {
        public Document Document { get; set; }
    }

    public partial class Document
    {
        public string Id { get; set; }
        public string CurrentSignerId { get; set; }
        public string Name { get; set; }
        public string Filename { get; set; }
        public object ExecutedAt { get; set; }
        public DateTimeOffset ExpiredAt { get; set; }
        public DateTimeOffset SentAt { get; set; }
        public string State { get; set; }
        public Uri ThumbnailUrl { get; set; }
        public Sender Sender { get; set; }
        public List<DocumentRecipient> Recipients { get; set; }
        public List<object> Audits { get; set; }
        public List<Uri> PageImageUrls { get; set; }
        public string SignedPdfUrl { get; set; }
        public Tags Tags { get; set; }
        public List<object> MergeFieldValues { get; set; }
        public List<FormField> FormFields { get; set; }
        public object EmbedCodes { get; set; }
        public bool InPerson { get; set; }
        public List<string> SharedWith { get; set; }
        public string IdentityMethod { get; set; }
        public bool PasscodePinEnabled { get; set; }
        public Uri OriginalFileUrl { get; set; }
        public Uri SignatureCertificateUrl { get; set; }
        public Uri MergedDocumentCertificateUrl { get; set; }
    }

    public partial class FormField
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Role { get; set; }
        public string Value { get; set; }
        public long Page { get; set; }
    }

    public partial class DocumentRecipient
    {
        public string RoleName { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string Status { get; set; }
        public string Id { get; set; }
        public Uri SignUrl { get; set; }
        public Uri RemindUrl { get; set; }
        public string Message { get; set; }
        public long Sequence { get; set; }
    }

    public partial class Sender
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public bool Signer { get; set; }
    }
}