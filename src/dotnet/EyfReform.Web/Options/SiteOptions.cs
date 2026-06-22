namespace EyfReform.Web.Options;

public sealed class SiteOptions
{
    public const string SectionName = "Site";

    public string ServiceName { get; set; } = "Help for early years providers";

    public string TrackingId { get; set; } = string.Empty;

    public string JsUrl { get; set; } = string.Empty;

    public string ClarityTrackingId { get; set; } = string.Empty;

    public string FeedbackUrl { get; set; } = string.Empty;

    public string PrivacyPolicyUrl { get; set; } = "/privacy-policy";
}
