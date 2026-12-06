using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vexcash.Application.CreditManagement;

namespace Vexcash.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/credits")]
public sealed class CreditsController(ICreditLookup creditLookup) : ControllerBase
{
    [HttpGet("lookup")]
    public async Task<IActionResult> Lookup([FromQuery] string creditNumber, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(creditNumber))
            return BadRequest();

        var creditId = await creditLookup.FindIdByCreditNumberAsync(creditNumber, cancellationToken);

        if (creditId is null)
            return NotFound();

        return Ok(new { CreditId = creditId.Value });
    }
}