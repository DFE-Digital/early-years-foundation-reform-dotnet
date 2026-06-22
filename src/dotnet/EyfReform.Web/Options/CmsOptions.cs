namespace EyfReform.Web.Options;

public sealed class CmsOptions
{
    public const string SectionName = "Cms";

    public string SpaceId { get; set; } = string.Empty;

    public string EnvironmentId { get; set; } = "master";

    public string DeliveryToken { get; set; } = string.Empty;

    public string PreviewToken { get; set; } = string.Empty;

    public bool PreviewMode { get; set; }
}
