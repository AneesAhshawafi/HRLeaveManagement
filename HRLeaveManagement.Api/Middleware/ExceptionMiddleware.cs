using System.Net;
using HRLeaveManagement.Api.Models;
using HRLeaveManagement.Application.Exceptions;

namespace HRLeaveManagement.Api.Middleware;

public sealed class ExceptionMiddleware(
    RequestDelegate next,
    ILogger<ExceptionMiddleware> logger,
    IHostEnvironment env)
{
    public async Task InvokeAsync(HttpContext httpContext)
    {
        try
        {
            await next(httpContext);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(httpContext, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var (statusCode, problem) = ex switch
        {
            BadRequestException badReq => (HttpStatusCode.BadRequest, new CustomProblemDetails
            {
                Title = badReq.Message,
                Status = StatusCodes.Status400BadRequest,
                Type = nameof(BadRequestException),
                Errors = badReq.ValidationErrors ?? new Dictionary<string, string[]>()
            }),
            NotFoundException notFound => (HttpStatusCode.NotFound, new CustomProblemDetails
            {
                Title = notFound.Message,
                Status = StatusCodes.Status404NotFound,
                Type = nameof(NotFoundException)
            }),
            ForbiddenAccessException forbidden => (HttpStatusCode.Forbidden, new CustomProblemDetails
            {
                Title = forbidden.Message,
                Status = StatusCodes.Status403Forbidden,
                Type = nameof(ForbiddenAccessException)
            }),
            _ => LogAndBuildInternalError(ex)
        };

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(problem);
    }

    private (HttpStatusCode, CustomProblemDetails) LogAndBuildInternalError(Exception ex)
    {
        logger.LogError(ex, "Unhandled exception occurred while processing {Method} {Path}",
            ex.TargetSite?.Name, ex.Message);

        return (HttpStatusCode.InternalServerError, new CustomProblemDetails
        {
            Title = env.IsDevelopment() ? ex.Message : "An unexpected server error occurred.",
            Status = StatusCodes.Status500InternalServerError,
            Type = nameof(HttpStatusCode.InternalServerError),
            Detail = env.IsDevelopment() ? ex.StackTrace : null
        });
    }
}
