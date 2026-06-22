using EyfReform.Web.Models;

namespace EyfReform.Web.Services;

public interface ICmsContentService
{
    Task<PageContent?> GetPageBySlugAsync(string slug, CancellationToken cancellationToken = default);

    Task<ResourceContent?> GetResourceByNameAsync(string name, CancellationToken cancellationToken = default);

    void InvalidateCache(DateTimeOffset timestamp);
}
