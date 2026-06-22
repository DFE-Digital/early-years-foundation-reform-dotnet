namespace EyfReform.Web.Models;

public sealed class PageContent
{
    public string Slug { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string HeroTitle { get; init; } = string.Empty;

    public string HeroDescription { get; init; } = string.Empty;

    public string Introduction { get; init; } = string.Empty;

    public string Body { get; init; } = string.Empty;

    public string MetaDescription { get; init; } = string.Empty;

    public string PageStyle { get; init; } = "default";

    public IReadOnlyList<string> ContentList { get; init; } = [];

    public IReadOnlyList<PageContent> Pages { get; init; } = [];

    public DateTimeOffset? CreatedAt { get; init; }

    public DateTimeOffset? UpdatedAt { get; init; }

    public DateTimeOffset? ReleasedAt { get; init; }
}
