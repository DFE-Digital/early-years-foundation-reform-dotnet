using EyfReform.Web.Options;
using EyfReform.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace EyfReform.Web.Controllers;

[Route("resources")]
public sealed class ResourcesController : Controller
{
    private readonly ICmsContentService _cmsContentService;
    private readonly CmsOptions _options;
    private readonly IWebHostEnvironment _hostEnvironment;

    public ResourcesController(
        ICmsContentService cmsContentService,
        IOptions<CmsOptions> options,
        IWebHostEnvironment hostEnvironment)
    {
        _cmsContentService = cmsContentService;
        _options = options.Value;
        _hostEnvironment = hostEnvironment;
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Show(string id, CancellationToken cancellationToken)
    {
        var previewAllowed = _options.PreviewMode || _hostEnvironment.IsEnvironment("Testing");
        if (!previewAllowed)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("~/Views/Errors/NotFound.cshtml");
        }

        var resource = await _cmsContentService.GetResourceByNameAsync(id, cancellationToken);
        if (resource is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("~/Views/Errors/NotFound.cshtml");
        }

        return Content(MarkdownRenderer.ToHtml(resource.Body), "text/html");
    }
}
