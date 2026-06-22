using EyfReform.Web.Models;
using EyfReform.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace EyfReform.Web.Controllers;

[Route("")]
public sealed class PagesController : Controller
{
    private static readonly HashSet<string> ReservedRoutes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "health", "404", "422", "500", "503", "change", "release", "settings", "resources"
        };

    private readonly ICmsContentService _cmsContentService;

    public PagesController(ICmsContentService cmsContentService)
    {
        _cmsContentService = cmsContentService;
    }

    [HttpGet("{section}")]
    public Task<IActionResult> Index(string section, CancellationToken cancellationToken)
    {
        if (HasInvalidSegment(section))
        {
            return Task.FromResult<IActionResult>(NotFound());
        }

        if (ReservedRoutes.Contains(section))
        {
            return Task.FromResult<IActionResult>(NotFound());
        }

        return RenderPageAsync(section, section, cancellationToken);
    }

    [HttpGet("{section}/{slug}")]
    public Task<IActionResult> Show(string section, string slug, CancellationToken cancellationToken)
    {
        if (HasInvalidSegment(section) || HasInvalidSegment(slug))
        {
            return Task.FromResult<IActionResult>(NotFound());
        }

        return RenderPageAsync(section, slug, cancellationToken);
    }

    [HttpGet("{section}/{overview}/{slug}")]
    public Task<IActionResult> ShowNested(string section, string overview, string slug, CancellationToken cancellationToken)
    {
        if (HasInvalidSegment(section) || HasInvalidSegment(overview) || HasInvalidSegment(slug))
        {
            return Task.FromResult<IActionResult>(NotFound());
        }

        return RenderPageAsync(section, slug, cancellationToken, overview);
    }

    private static bool HasInvalidSegment(string segment)
    {
        return string.IsNullOrWhiteSpace(segment) || segment.Contains('.', StringComparison.Ordinal);
    }

    private async Task<IActionResult> RenderPageAsync(string section, string lookupSlug, CancellationToken cancellationToken, string? overview = null)
    {
        var page = await _cmsContentService.GetPageBySlugAsync(lookupSlug, cancellationToken);
        if (page is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("~/Views/Errors/NotFound.cshtml");
        }

        var breadcrumbs = new Dictionary<string, string>
        {
            ["Home"] = "/"
        };

        if (!string.Equals(section, "home", StringComparison.OrdinalIgnoreCase))
        {
            breadcrumbs[section] = $"/{section}";
        }

        if (!string.IsNullOrWhiteSpace(overview))
        {
            breadcrumbs[overview] = $"/{section}/{overview}";
        }

        if (!string.Equals(lookupSlug, section, StringComparison.OrdinalIgnoreCase))
        {
            breadcrumbs[lookupSlug] = Request.Path;
        }

        var signupTask = _cmsContentService.GetResourceByNameAsync("ctas.signup", cancellationToken);
        var feedbackTask = _cmsContentService.GetResourceByNameAsync("ctas.feedback", cancellationToken);
        var contentFooterTask = _cmsContentService.GetResourceByNameAsync("ctas.content_footer", cancellationToken);
        var otherResourcesTask = _cmsContentService.GetResourceByNameAsync("other_useful_resources", cancellationToken);
        await Task.WhenAll(signupTask, feedbackTask, contentFooterTask, otherResourcesTask);

        var model = new PageViewModel
        {
            Page = page,
            Section = section,
            Slug = lookupSlug,
            BodyHtml = MarkdownRenderer.ToHtml(page.Body),
            IntroductionHtml = MarkdownRenderer.ToHtml(page.Introduction),
            Breadcrumbs = breadcrumbs,
            Signup = signupTask.Result ?? new ResourceContent(),
            Feedback = feedbackTask.Result ?? new ResourceContent(),
            ContentFooter = contentFooterTask.Result ?? new ResourceContent(),
            OtherUsefulResources = otherResourcesTask.Result ?? new ResourceContent()
        };

        return View("~/Views/Pages/Show.cshtml", model);
    }
}
