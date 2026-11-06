using Domain.Entities;
using Domain.Enums;
using IBusinessLogic;
using Microsoft.AspNetCore.Mvc;
using Models;
using WebApi.Filters;

namespace WebApi.Controllers;

[ApiController]
[Route("api/elo-rules")]
public class EloRulesController(IEloRuleService eloRuleService) : ControllerBase
{
    [HttpPost]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Create(CreateEloRuleRequest request)
    {
        var (rule, notification) = eloRuleService.CreateEloRule(request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Created($"/api/elo-rules/{rule!.Id}", ToResponse(rule));
    }

    [HttpGet]
    [AuthorizationFilter]
    public IActionResult GetAll()
    {
        return Ok(eloRuleService.GetEloRules().Select(ToResponse));
    }

    [HttpGet("{id:guid}")]
    [AuthorizationFilter]
    public IActionResult GetById(Guid id)
    {
        var (rule, notification) = eloRuleService.GetEloRule(id);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ToResponse(rule!));
    }

    [HttpPut("{id:guid}")]
    [AuthorizationFilter(Role.Administrator)]
    public IActionResult Update(Guid id, UpdateEloRuleRequest request)
    {
        var (rule, notification) = eloRuleService.UpdateEloRule(id, request);

        if(notification.HasErrors)
        {
            return NotificationHttpResult.From(notification);
        }

        return Ok(ToResponse(rule!));
    }

    private static EloRuleResponse ToResponse(EloRule rule)
    {
        return new EloRuleResponse(rule.Id, rule.Name, rule.KFactor);
    }
}
