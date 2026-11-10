using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Models;

namespace WebApi.Controllers;

[ApiController]
[Route("api/audit-logs")]
public class AuditLogsController(IAuditService auditService) : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll()
    {
        _ = auditService;
        return Ok(Array.Empty<AuditEntryResponse>());
    }
}
