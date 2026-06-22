using Microsoft.AspNetCore.Mvc;

namespace EyfReform.Web.Controllers;

[ApiController]
[Route("health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Check()
    {
        return Ok(new
        {
            status = "OK",
            version = Environment.GetEnvironmentVariable("RELEASE_VERSION") ?? "-",
            sha = Environment.GetEnvironmentVariable("SHA"),
            environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"
        });
    }
}
