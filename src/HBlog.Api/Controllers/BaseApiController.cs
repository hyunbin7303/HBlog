using HBlog.Contract.Common;
using HBlog.Infrastructure.Helpers;
using Microsoft.AspNetCore.Mvc;
namespace HBlog.Api.Controllers
{
    [ServiceFilter(typeof(LogUserActivity))]
    [Route("api")]
    [ApiController]
    public class BaseApiController : ControllerBase
    {
        protected ActionResult ToResponse(ServiceResult result)
            => result.IsSuccess ? NoContent() : Failure(result.Error, result.Message);

        protected ActionResult<T> ToResponse<T>(ServiceResult<T> result)
            => result.IsSuccess ? result.Value : Failure(result.Error, result.Message);

        protected ObjectResult Failure(ServiceError error, string message) => Problem(
            detail: message,
            statusCode: error switch
            {
                ServiceError.NotFound => StatusCodes.Status404NotFound,
                ServiceError.Conflict => StatusCodes.Status409Conflict,
                ServiceError.Unavailable => StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status400BadRequest,
            });
    }
    public record ApiResponse<T>(T Data, bool Success = true, string? ErrorMessage = null);
}