using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MedCore.API.Controllers.ExceptionHandlerController
{
    [Route("api/[controller]")]
    [ApiController]
    public class ErrorController(ILogger<ErrorController> logger) : ControllerBase
    {
        private readonly ILogger<ErrorController> _logger = logger;

        [Route("/error")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult Error()
        {
            var exception = HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;

            if (exception is not null)
            {
                _logger.LogError(
                    exception,
                    "Unhandled production exception. TraceId: {TraceId}, Method: {Method}, Path: {Path}",
                    HttpContext.TraceIdentifier,
                    HttpContext.Request.Method,
                    HttpContext.Request.Path);
            }


            ProblemDetails problemDetails = exception switch
            {
                _ => new ProblemDetails
                {
                    Type = "https://yourapi.com/probs/internal-server-error",
                    Title = "Internal Server Error",
                    Status = StatusCodes.Status500InternalServerError,
                    Detail = "An unexpected error occurred.",
                    Instance = HttpContext.Request.Path
                }
            };

            return StatusCode(problemDetails.Status!.Value, problemDetails);
        }

        [Route("/error-development")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult ErrorDevelopment(
            [FromServices] IWebHostEnvironment env)
        {
            if (!env.IsDevelopment())
                return NotFound();

            var exception = HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;


            if (exception is not null)
            {
                _logger.LogError(
                    exception,
                    "Unhandled production exception. TraceId: {TraceId}, Method: {Method}, Path: {Path}",
                    HttpContext.TraceIdentifier,
                    HttpContext.Request.Method,
                    HttpContext.Request.Path);
            }

            var problemDetails = new ProblemDetails
            {
                Type = "about:blank",
                Title = exception?.GetType().Name,
                Status = StatusCodes.Status500InternalServerError,
                Detail = exception?.Message,
                Instance = HttpContext.Request.Path
            };

            problemDetails.Extensions["stackTrace"] = exception?.StackTrace;
            problemDetails.Extensions["timestamp"] = DateTime.UtcNow;

            return StatusCode(problemDetails.Status!.Value, problemDetails);
        }

    }
}
