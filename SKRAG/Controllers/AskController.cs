using Microsoft.AspNetCore.Mvc;
using SKRAG.Application;

namespace SKRAG.Controllers;

[ApiController]
[Route("api/v1/[controller]/[action]")]
public class AskController(IPromptService promptService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Query([FromQuery] string question, CancellationToken cancellationToken)
    {
        var response = await promptService.ProcessRagPromptAsync(question, cancellationToken);
        return Ok(response);
    }
}