using Grpc.Core;

namespace AdminBackend.Services;

/// <summary>
/// Translates errors from the Data Service (gRPC status codes) into HTTP responses for the website.
/// </summary>
public sealed class GrpcErrorMiddleware(RequestDelegate next, ILogger<GrpcErrorMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (RpcException e)
        {
            int status = e.StatusCode switch
            {
                StatusCode.NotFound => StatusCodes.Status404NotFound,
                StatusCode.InvalidArgument => StatusCodes.Status400BadRequest,
                StatusCode.AlreadyExists or StatusCode.FailedPrecondition => StatusCodes.Status409Conflict,
                StatusCode.Unavailable or StatusCode.DeadlineExceeded => StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status500InternalServerError
            };

            string message = status == StatusCodes.Status503ServiceUnavailable
                ? "The Data Service is not reachable. Please try again later."
                : e.Status.Detail;

            if (status >= 500)
            {
                logger.LogError(e, "Data Service call failed");
            }

            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new { error = message });
        }
        catch (ArgumentException e)
        {
            // Invalid input from the website, e.g. an unknown spot status.
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { error = e.Message });
        }
    }
}
