using Microsoft.AspNetCore.Mvc;

namespace EyfReform.Web.Controllers;

[Route("settings")]
public sealed class SettingsController : Controller
{
    [HttpPost]
    public IActionResult Create([FromForm(Name = "track_analytics")] string? trackAnalytics, [FromForm(Name = "return_url")] string? returnUrl)
    {
        var choice = string.Equals(trackAnalytics, "Yes", StringComparison.OrdinalIgnoreCase) ? "Yes" : "No";

        Response.Cookies.Append("track_analytics_v2", choice, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddYears(1)
        });

        TempData["CookieMessage"] = "Your cookie settings were saved.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return Redirect("/");
    }
}
