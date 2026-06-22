using System.Text.Json;
using EyfReform.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace EyfReform.Web.Controllers;

[ApiController]
[Route("")]
public sealed class HookController : ControllerBase
{
    private readonly ICmsContentService _cmsContentService;
    private readonly ILogger<HookController> _logger;

    public HookController(ICmsContentService cmsContentService, ILogger<HookController> logger)
    {
        _cmsContentService = cmsContentService;
        _logger = logger;
    }

    [HttpPost("release")]
    public IActionResult Release([FromBody] JsonElement payload)
    {
        return ProcessWebhook(payload, "completedAt", "release");
    }

    [HttpPost("change")]
    public IActionResult Change([FromBody] JsonElement payload)
    {
        return ProcessWebhook(payload, "updatedAt", "change");
    }

    private IActionResult ProcessWebhook(JsonElement payload, string timeField, string actionName)
    {
        try
        {
            var timestamp = DateTimeOffset.UtcNow;
            if (payload.TryGetProperty("sys", out var sys)
                && sys.TryGetProperty(timeField, out var rawTimestamp)
                && rawTimestamp.ValueKind == JsonValueKind.String
                && DateTimeOffset.TryParse(rawTimestamp.GetString(), out var parsedTimestamp))
            {
                timestamp = parsedTimestamp;
            }

            _cmsContentService.InvalidateCache(timestamp);

            var releaseId = payload.TryGetProperty("sys", out var sysNode) && sysNode.TryGetProperty("id", out var id)
                ? id.GetString()
                : string.Empty;

            _logger.LogInformation("Processed {ActionName} webhook for release id {ReleaseId} at {Timestamp}", actionName, releaseId, timestamp);

            return Ok(new { status = $"content {actionName} received" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected webhook processing error");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }
}
