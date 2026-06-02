using cupid_pubsub.Contracts;
using cupid_pubsub.Registry;
using cupid_pubsub.Services;
using Microsoft.AspNetCore.Mvc;

namespace cupid_pubsub.Controllers;

[ApiController]
[Route("cupid")]
public sealed class CupidController(
    IPersonRegistry registry,
    ICupidLetterSender sender
) : ControllerBase
{
    [HttpGet("status")]
    public ActionResult<CupidStatusDto> GetStatus()
    {
        var online = registry.Snapshot().Count;
        return Ok(new CupidStatusDto(OnlinePeople: online, ServerTimeUtc: DateTime.UtcNow));
    }

    [HttpPost("send-now")]
    public async Task<IActionResult> SendNow(CancellationToken ct)
    {
        await sender.SendLettersOnce(ct);
        return Accepted();
    }
}

