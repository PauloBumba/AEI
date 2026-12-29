using System.Text.Json;

namespace AEI.Api.Middleware;

/// <summary>
/// Traduz excepções de domínio/aplicação para o envelope ApiResponse com
/// erros em pt-BR — mesmo mapeamento do InfraControl:
/// ArgumentException → 400, KeyNotFoundException → 404,
/// InvalidOperationException → 409, UnauthorizedAccessException → 401.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            var (status, message) = exception switch
            {
                ArgumentException arg => (StatusCodes.Status400BadRequest, arg.Message),
                KeyNotFoundException notFound => (StatusCodes.Status404NotFound, notFound.Message),
                UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Não autorizado."),
                InvalidOperationException conflict => (StatusCodes.Status409Conflict, conflict.Message),
                _ => (StatusCodes.Status500InternalServerError, "Erro interno do servidor.")
            };

            if (status >= 500)
                logger.LogError(exception, "Unhandled exception on {Path}", context.Request.Path);

            if (context.Response.HasStarted)
                throw;

            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                isSuccess = false,
                data = (object?)null,
                errors = new[] { message }
            }));
        }
    }
}
