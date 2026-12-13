using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomBooking.Api.Common;

public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(this Result<T> result)
    {
        if (result.IsSuccess)
        {
            return new OkObjectResult(result.Value);
        }

        return result.ToErrorActionResult();
    }

    public static IActionResult ToCreatedResult<T>(this Result<T> result, string locationUri)
    {
        if (result.IsSuccess)
        {
            return new CreatedResult(locationUri, result.Value);
        }

        return result.ToErrorActionResult();
    }

    public static IActionResult ToNoContentResult(this Result result)
    {
        if (result.IsSuccess)
        {
            return new NoContentResult();
        }

        return result.ToErrorActionResult();
    }

    public static IActionResult ToErrorActionResult(this Result result)
    {
        var payload = new ErrorResponse(result.ErrorMessage ?? "An unexpected error occurred.");

        return result.ErrorType switch
        {
            ErrorType.Validation => new BadRequestObjectResult(payload),
            ErrorType.Conflict => new ConflictObjectResult(payload),
            ErrorType.NotFound => new NotFoundObjectResult(payload),
            _ => new ObjectResult(payload) { StatusCode = StatusCodes.Status500InternalServerError }
        };
    }
}
