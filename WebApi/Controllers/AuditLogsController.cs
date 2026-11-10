using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Models;

namespace WebApi.Controllers;

[ApiController]
[Route("api/audit-logs")]
public class AuditLogsController(IAuditService auditService) : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll([FromQuery] string? entity, [FromQuery] Guid? entityId, [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        var (entries, notification) = auditService.GetEntries(new GetAuditLogsQuery(entity, entityId,
            from?.ToUniversalTime(), to?.ToUniversalTime()));

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(entries);
    }
}
