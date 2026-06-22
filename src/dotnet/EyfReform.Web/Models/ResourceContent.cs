namespace EyfReform.Web.Models;

public sealed class ResourceContent
{
    public string Name { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Body { get; init; } = string.Empty;

    public string LinkToText { get; init; } = string.Empty;

    public string LinkTo { get; init; } = string.Empty;

    public IReadOnlyList<ResourceContent> Resources { get; init; } = [];

    public ImageContent? Image { get; init; }
}
