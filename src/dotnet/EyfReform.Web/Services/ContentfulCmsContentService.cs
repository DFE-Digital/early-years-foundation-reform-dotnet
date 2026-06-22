using System.Net.Http.Headers;
using System.Text.Json;
using EyfReform.Web.Models;
using EyfReform.Web.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace EyfReform.Web.Services;

public sealed class ContentfulCmsContentService : ICmsContentService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly CmsOptions _options;
    private readonly ILogger<ContentfulCmsContentService> _logger;

    public ContentfulCmsContentService(
        IHttpClientFactory httpClientFactory,
        IMemoryCache cache,
        IOptions<CmsOptions> options,
        ILogger<ContentfulCmsContentService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<PageContent?> GetPageBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return null;
        }

        var cacheKey = $"page:{slug.Trim().ToLowerInvariant()}";
        return await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;

            var page = await TryFetchPageAsync(slug, cancellationToken);
            return page ?? PlaceholderPage(slug);
        });
    }

    public async Task<ResourceContent?> GetResourceByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var cacheKey = $"resource:{name.Trim().ToLowerInvariant()}";
        return await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;

            var resource = await TryFetchResourceAsync(name, cancellationToken);
            return resource ?? PlaceholderResource(name);
        });
    }

    public void InvalidateCache(DateTimeOffset timestamp)
    {
        _logger.LogInformation("Invalidating CMS cache at {Timestamp}", timestamp);
        if (_cache is MemoryCache concreteCache)
        {
            concreteCache.Compact(1.0);
        }
    }

    private async Task<PageContent?> TryFetchPageAsync(string slug, CancellationToken cancellationToken)
    {
        try
        {
            var query = "content_type=helpPage&include=2&fields.slug=" + Uri.EscapeDataString(slug);
            var document = await ExecuteContentfulQueryAsync(query, cancellationToken);
            if (document is null)
            {
                return null;
            }

            using (document)
            {
                var root = document.RootElement;
                if (!TryGetFirstItem(root, out var item))
                {
                    return null;
                }

                var includes = IndexIncludedEntries(root);
                return MapPage(item, includes, slug);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch page by slug {Slug}", slug);
            return null;
        }
    }

    private async Task<ResourceContent?> TryFetchResourceAsync(string name, CancellationToken cancellationToken)
    {
        try
        {
            var query = "content_type=helpResource&include=2&fields.name=" + Uri.EscapeDataString(name);
            var document = await ExecuteContentfulQueryAsync(query, cancellationToken);
            if (document is null)
            {
                return null;
            }

            using (document)
            {
                var root = document.RootElement;
                if (!TryGetFirstItem(root, out var item))
                {
                    return null;
                }

                var includes = IndexIncludedEntries(root);
                var assets = IndexIncludedAssets(root);
                return MapResource(item, includes, assets, name);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch resource by name {ResourceName}", name);
            return null;
        }
    }

    private async Task<JsonDocument?> ExecuteContentfulQueryAsync(string query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.SpaceId))
        {
            _logger.LogWarning("Cms:SpaceId is not configured; using placeholder content.");
            return null;
        }

        var token = _options.PreviewMode ? _options.PreviewToken : _options.DeliveryToken;
        if (string.IsNullOrWhiteSpace(token))
        {
            _logger.LogWarning("Cms token is not configured; using placeholder content.");
            return null;
        }

        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var host = _options.PreviewMode ? "preview.contentful.com" : "cdn.contentful.com";
        var env = string.IsNullOrWhiteSpace(_options.EnvironmentId) ? "master" : _options.EnvironmentId;
        var url = $"https://{host}/spaces/{_options.SpaceId}/environments/{env}/entries?{query}";

        using var response = await client.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Contentful request failed: {StatusCode} {Url}", response.StatusCode, url);
            return null;
        }

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonDocument.Parse(content);
    }

    private static bool TryGetFirstItem(JsonElement root, out JsonElement item)
    {
        item = default;
        if (!root.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array || items.GetArrayLength() == 0)
        {
            return false;
        }

        item = items[0];
        return true;
    }

    private static Dictionary<string, JsonElement> IndexIncludedEntries(JsonElement root)
    {
        var result = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        if (!root.TryGetProperty("includes", out var includes)
            || !includes.TryGetProperty("Entry", out var entries)
            || entries.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (var entry in entries.EnumerateArray())
        {
            if (TryGetEntryId(entry, out var id))
            {
                result[id] = entry;
            }
        }

        return result;
    }

    private static Dictionary<string, JsonElement> IndexIncludedAssets(JsonElement root)
    {
        var result = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        if (!root.TryGetProperty("includes", out var includes)
            || !includes.TryGetProperty("Asset", out var assets)
            || assets.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (var asset in assets.EnumerateArray())
        {
            if (TryGetEntryId(asset, out var id))
            {
                result[id] = asset;
            }
        }

        return result;
    }

    private static bool TryGetEntryId(JsonElement entry, out string id)
    {
        id = string.Empty;
        if (!entry.TryGetProperty("sys", out var sys)
            || !sys.TryGetProperty("id", out var idNode)
            || idNode.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        id = idNode.GetString() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(id);
    }

    private static string? GetStringField(JsonElement fields, string name)
    {
        if (!fields.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return value.GetString();
    }

    private static IReadOnlyList<string> GetStringArrayField(JsonElement fields, string name)
    {
        if (!fields.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return value.EnumerateArray()
            .Where(item => item.ValueKind == JsonValueKind.String)
            .Select(item => item.GetString() ?? string.Empty)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .ToArray();
    }

    private static bool TryGetFields(JsonElement entry, out JsonElement fields)
    {
        if (!entry.TryGetProperty("fields", out fields) || fields.ValueKind != JsonValueKind.Object)
        {
            fields = default;
            return false;
        }

        return true;
    }

    private static IReadOnlyList<string> GetEntryLinkIds(JsonElement fields, string name)
    {
        if (!fields.TryGetProperty(name, out var nodes) || nodes.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var ids = new List<string>();
        foreach (var node in nodes.EnumerateArray())
        {
            if (node.TryGetProperty("sys", out var sys)
                && sys.TryGetProperty("id", out var idNode)
                && idNode.ValueKind == JsonValueKind.String)
            {
                var id = idNode.GetString();
                if (!string.IsNullOrWhiteSpace(id))
                {
                    ids.Add(id);
                }
            }
        }

        return ids;
    }

    private static string? GetSingleEntryLinkId(JsonElement fields, string name)
    {
        if (!fields.TryGetProperty(name, out var linkNode) || linkNode.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!linkNode.TryGetProperty("sys", out var sys)
            || !sys.TryGetProperty("id", out var idNode)
            || idNode.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return idNode.GetString();
    }

    private static DateTimeOffset? GetDateFromSys(JsonElement entry, params string[] candidateNames)
    {
        if (!entry.TryGetProperty("sys", out var sys))
        {
            return null;
        }

        foreach (var candidate in candidateNames)
        {
            if (sys.TryGetProperty(candidate, out var dateNode)
                && dateNode.ValueKind == JsonValueKind.String
                && DateTimeOffset.TryParse(dateNode.GetString(), out var parsed))
            {
                return parsed;
            }
        }

        return null;
    }

    private static PageContent MapPage(JsonElement entry, Dictionary<string, JsonElement> includes, string fallbackSlug)
    {
        if (!TryGetFields(entry, out var fields))
        {
            return PlaceholderPage(fallbackSlug);
        }

        var pages = new List<PageContent>();
        foreach (var childId in GetEntryLinkIds(fields, "pages"))
        {
            if (!includes.TryGetValue(childId, out var childEntry) || !TryGetFields(childEntry, out var childFields))
            {
                continue;
            }

            pages.Add(new PageContent
            {
                Slug = GetStringField(childFields, "slug") ?? childId,
                Title = GetStringField(childFields, "title") ?? childId,
                HeroDescription = GetStringField(childFields, "heroDescription") ?? string.Empty,
                MetaDescription = GetStringField(childFields, "metaDescription") ?? string.Empty,
                PageStyle = GetStringField(childFields, "pageStyle") ?? "default"
            });
        }

        return new PageContent
        {
            Slug = GetStringField(fields, "slug") ?? fallbackSlug,
            Title = GetStringField(fields, "title") ?? fallbackSlug,
            HeroTitle = GetStringField(fields, "heroTitle") ?? string.Empty,
            HeroDescription = GetStringField(fields, "heroDescription") ?? string.Empty,
            Introduction = GetStringField(fields, "introduction") ?? string.Empty,
            Body = GetStringField(fields, "body") ?? string.Empty,
            MetaDescription = GetStringField(fields, "metaDescription") ?? string.Empty,
            PageStyle = GetStringField(fields, "pageStyle") ?? "default",
            ContentList = GetStringArrayField(fields, "contentList"),
            Pages = pages,
            CreatedAt = GetDateFromSys(entry, "createdAt"),
            UpdatedAt = GetDateFromSys(entry, "updatedAt"),
            ReleasedAt = GetDateFromSys(entry, "firstPublishedAt", "publishedAt")
        };
    }

    private static ResourceContent MapResource(
        JsonElement entry,
        Dictionary<string, JsonElement> includes,
        Dictionary<string, JsonElement> assets,
        string fallbackName)
    {
        if (!TryGetFields(entry, out var fields))
        {
            return PlaceholderResource(fallbackName);
        }

        var nestedResources = new List<ResourceContent>();
        foreach (var resourceId in GetEntryLinkIds(fields, "resources"))
        {
            if (!includes.TryGetValue(resourceId, out var nestedEntry) || !TryGetFields(nestedEntry, out var nestedFields))
            {
                continue;
            }

            nestedResources.Add(new ResourceContent
            {
                Name = GetStringField(nestedFields, "name") ?? resourceId,
                Title = GetStringField(nestedFields, "title") ?? string.Empty,
                Body = GetStringField(nestedFields, "body") ?? string.Empty,
                LinkTo = GetStringField(nestedFields, "linkTo") ?? "#",
                LinkToText = GetStringField(nestedFields, "linkToText") ?? string.Empty
            });
        }

        ImageContent? image = null;
        var imageLinkId = GetSingleEntryLinkId(fields, "image");
        if (!string.IsNullOrWhiteSpace(imageLinkId)
            && assets.TryGetValue(imageLinkId, out var assetEntry)
            && TryGetFields(assetEntry, out var assetFields))
        {
            var fileUrl = string.Empty;
            if (assetFields.TryGetProperty("file", out var fileNode)
                && fileNode.ValueKind == JsonValueKind.Object
                && fileNode.TryGetProperty("url", out var urlNode)
                && urlNode.ValueKind == JsonValueKind.String)
            {
                fileUrl = urlNode.GetString() ?? string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(fileUrl))
            {
                if (fileUrl.StartsWith("//", StringComparison.Ordinal))
                {
                    fileUrl = "https:" + fileUrl;
                }

                image = new ImageContent
                {
                    Url = fileUrl,
                    Description = GetStringField(assetFields, "description") ?? string.Empty,
                    Title = GetStringField(assetFields, "title") ?? string.Empty
                };
            }
        }

        return new ResourceContent
        {
            Name = GetStringField(fields, "name") ?? fallbackName,
            Title = GetStringField(fields, "title") ?? $"Title for {fallbackName}",
            Body = GetStringField(fields, "body") ?? $"Body for {fallbackName}",
            LinkTo = GetStringField(fields, "linkTo") ?? "#",
            LinkToText = GetStringField(fields, "linkToText") ?? $"Link for {fallbackName}",
            Resources = nestedResources,
            Image = image
        };
    }

    private static PageContent PlaceholderPage(string slug)
    {
        var readableSlug = slug.Replace('-', ' ').Trim();
        var title = string.IsNullOrWhiteSpace(readableSlug) ? "Untitled" :
            char.ToUpperInvariant(readableSlug[0]) + readableSlug[1..];

        return new PageContent
        {
            Slug = slug,
            Title = title,
            HeroTitle = title,
            HeroDescription = "Placeholder page while CMS config is being migrated.",
            Body = "Content is not yet configured for this page.",
            UpdatedAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    private static ResourceContent PlaceholderResource(string name)
    {
        return new ResourceContent
        {
            Name = name,
            Title = $"Title for {name}",
            Body = $"Body for {name}",
            LinkTo = "#",
            LinkToText = $"Link for {name}"
        };
    }
}
