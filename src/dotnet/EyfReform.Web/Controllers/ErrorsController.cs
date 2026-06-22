using Microsoft.AspNetCore.Mvc;

namespace EyfReform.Web.Controllers;

[Route("")]
public sealed class ErrorsController : Controller
{
    [HttpGet("404")]
    public IActionResult NotFoundPage()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        return View("~/Views/Errors/NotFound.cshtml");
    }

    [HttpGet("422")]
    public IActionResult UnprocessableEntityPage()
    {
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View("~/Views/Errors/UnprocessableEntity.cshtml");
    }

    [HttpGet("500")]
    public IActionResult InternalServerErrorPage()
    {
        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View("~/Views/Errors/InternalServerError.cshtml");
    }

    [HttpGet("503")]
    public IActionResult ServiceUnavailablePage()
    {
        Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        return View("~/Views/Errors/ServiceUnavailable.cshtml");
    }
}
