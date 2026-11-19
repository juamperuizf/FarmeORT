using Domain.Shared.Validation;
using Microsoft.AspNetCore.Mvc;
using Models;

namespace WebApi;

public static class NotificationHttpResult
{
    public static IActionResult From(Notification notification)
    {
        var response = new ErrorResponse(notification.Errors.Select(error => error.Message).ToArray());

        if(notification.Errors.Any(error => error.Kind == NotificationErrorKind.Validation))
        {
            return new BadRequestObjectResult(response);
        }

        if(notification.Errors.Any(error => error.Kind == NotificationErrorKind.Conflict))
        {
            return new ConflictObjectResult(response);
        }

        if(notification.Errors.Any(error => error.Kind == NotificationErrorKind.NotFound))
        {
            return new NotFoundObjectResult(response);
        }

        if(notification.Errors.Any(error => error.Kind == NotificationErrorKind.AuthenticationFailed))
        {
            return new UnauthorizedResult();
        }

        if(notification.Errors.Any(error => error.Kind == NotificationErrorKind.Forbidden))
        {
            return new ObjectResult(response) { StatusCode = StatusCodes.Status403Forbidden };
        }

        throw new InvalidOperationException("Notification has no recognized errors.");
    }
}
