using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RightSignatureApi.Model
{
    public partial class GetReusableTemplateResponse
    {
        public ReusableTemplate ReusableTemplate { get; set; }
    }

    public partial class ReusableTemplate
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public Creator Creator { get; set; }
        public long ExpiresIn { get; set; }
        public bool SignerSequencing { get; set; }
        public List<object> SharedWith { get; set; }
        public string DistributionMethod { get; set; }
        public string IdentityMethod { get; set; }
        public bool Kba { get; set; }
        public bool Passcode { get; set; }
        public string Filename { get; set; }
        public Tags Tags { get; set; }
        public string UserId { get; set; }
        public List<Role> Roles { get; set; }
        public List<MergeFieldComponent> MergeFieldComponents { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
        public Uri ThumbnailUrl { get; set; }
        public List<Uri> PageImageUrls { get; set; }
    }

    public partial class MergeFieldComponent
    {
        public string Id { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public long Page { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public Metadata Metadata { get; set; }
        public string Name { get; set; }
        public object AssignedTo { get; set; }
        public string Type { get; set; }
        public bool IsMergeField { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
    }

    public partial class Metadata
    {
        public string Value { get; set; }
        public string FontSize { get; set; }
        public string HelpText { get; set; }
        public bool Multiline { get; set; }
        public string TextAlign { get; set; }
        public string DateFormat { get; set; }
        public bool IsRequired { get; set; }
        public bool Transparent { get; set; }
        public List<object> SelectOptions { get; set; }
        public string GroupRequirement { get; set; }
    }

    public partial class Role
    {
        public string Name { get; set; }
        public string Message { get; set; }
        public long Sequence { get; set; }
        public bool IsSender { get; set; }
        public string SignerName { get; set; }
        public string SignerEmail { get; set; }
        public bool SignerOmitted { get; set; }
    }

    public partial class Tags : Dictionary<string, string>
    {
    }
}
