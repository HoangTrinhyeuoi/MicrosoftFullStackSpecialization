using Microsoft.AspNetCore.Mvc;

namespace UserManagementAPI.Controllers;

[ApiController]
[Route("api/diag")]
public class DiagnosticsController : ControllerBase
{
    // GET /api/diag/boom -> throws an exception to test error middleware
    [HttpGet("boom")]
    public IActionResult Boom()
    {
        throw new InvalidOperationException("Simulated failure for testing error handling middleware.");
    }
}