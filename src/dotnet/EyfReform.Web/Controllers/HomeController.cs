using EyfReform.Web.Models;
using EyfReform.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace EyfReform.Web.Controllers;

[Route("")]
public sealed class HomeController : Controller
{
    private readonly ICmsContentService _cmsContentService;

    public HomeController(ICmsContentService cmsContentService)
    {
        _cmsContentService = cmsContentService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var page = await _cmsContentService.GetPageBySlugAsync("home", cancellationToken);
        if (page is null)
        {
            return View("~/Views/Errors/NotFound.cshtml");
        }

        var signupTask = _cmsContentService.GetResourceByNameAsync("ctas.signup", cancellationToken);
        var feedbackTask = _cmsContentService.GetResourceByNameAsync("ctas.feedback", cancellationToken);
        var contentFooterTask = _cmsContentService.GetResourceByNameAsync("ctas.content_footer", cancellationToken);
        var otherResourcesTask = _cmsContentService.GetResourceByNameAsync("other_useful_resources", cancellationToken);
        await Task.WhenAll(signupTask, feedbackTask, contentFooterTask, otherResourcesTask);

        var model = new PageViewModel
        {
            Page = page,
            Slug = "home",
            Section = "home",
            BodyHtml = MarkdownRenderer.ToHtml(page.Body),
            IntroductionHtml = MarkdownRenderer.ToHtml(page.Introduction),
            Breadcrumbs = new Dictionary<string, string> { ["Home"] = "/" },
            Signup = signupTask.Result ?? new ResourceContent(),
            Feedback = feedbackTask.Result ?? new ResourceContent(),
            ContentFooter = contentFooterTask.Result ?? new ResourceContent(),
            OtherUsefulResources = otherResourcesTask.Result ?? new ResourceContent()
        };

        return View(model);
    }
}
