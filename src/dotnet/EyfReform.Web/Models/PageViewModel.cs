namespace EyfReform.Web.Models;

public sealed class PageViewModel
{
    public required PageContent Page { get; init; }

    public string BodyHtml { get; init; } = string.Empty;

    public string IntroductionHtml { get; init; } = string.Empty;

    public string Section { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public IReadOnlyDictionary<string, string> Breadcrumbs { get; init; } = new Dictionary<string, string>();

    public ResourceContent Signup { get; init; } = new();

    public ResourceContent Feedback { get; init; } = new();

    public ResourceContent ContentFooter { get; init; } = new();

    public ResourceContent OtherUsefulResources { get; init; } = new();

    public bool HasChildren => Page.Pages.Count > 0;

    public bool IsSideNavigation => string.Equals(Page.PageStyle, "side-nav", StringComparison.OrdinalIgnoreCase);

    public bool IsCards => string.Equals(Page.PageStyle, "cards", StringComparison.OrdinalIgnoreCase);
}
