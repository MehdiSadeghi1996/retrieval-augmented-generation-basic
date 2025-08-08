using Microsoft.AspNetCore.Mvc;
using SKRAG.Application;

namespace SKRAG.Controllers;

[ApiController]
[Route("api/v1/[controller]/[action]")]
public class FactController(IPromptService promptService) : ControllerBase
{
    [HttpPut]
    public async Task<IActionResult> Put([FromQuery] string fact, CancellationToken cancellationToken)
    {
        await promptService.AddToMemoryAsync(fact, cancellationToken);
        return NoContent();
    }
}