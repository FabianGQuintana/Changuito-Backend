using System.Diagnostics;
using System.Text.Json;
using ChanguitoApp.Application.Common.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppValidationException = ChanguitoApp.Application.Common.Exceptions.ValidationException;

namespace ChanguitoApp.API.Middleware
{
    /// <summary>
    /// Middleware global que traduce las excepciones controladas (y las inesperadas)
    /// a respuestas ProblemDetails sin filtrar detalles internos fuera de Development.
    /// </summary>
    public class ExceptionHandlingMiddleware
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;
        private readonly IHostEnvironment _environment;

        public ExceptionHandlingMiddleware(
            RequestDelegate next,
            ILogger<ExceptionHandlingMiddleware> logger,
            IHostEnvironment environment)
        {
            _next = next;
            _logger = logger;
            _environment = environment;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // El cliente canceló la petición: no hay respuesta que escribir.
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            if (context.Response.HasStarted)
            {
                _logger.LogError(exception, "La respuesta ya comenzó y no se pudo manejar la excepción.");
                throw exception;
            }

            var (statusCode, title, detail) = MapException(exception);

            if (statusCode >= StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(exception, "Error no controlado procesando {Path}.", context.Request.Path);
            }
            else
            {
                _logger.LogWarning(exception, "Error controlado procesando {Path}.", context.Request.Path);
            }

            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = context.Request.Path
            };

            problem.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;

            if (exception is AppValidationException validationException)
            {
                problem.Extensions["errors"] = validationException.Errors;
            }

            if (exception is AccountLockedException lockedException && lockedException.LockoutEndUtc.HasValue)
            {
                problem.Extensions["lockoutEndUtc"] = lockedException.LockoutEndUtc.Value;
            }

            if (_environment.IsDevelopment())
            {
                problem.Extensions["exception"] = exception.ToString();
            }

            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/problem+json; charset=utf-8";

            await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
        }

        private (int StatusCode, string Title, string Detail) MapException(Exception exception)
        {
            return exception switch
            {
                AppValidationException validation => (
                    StatusCodes.Status400BadRequest,
                    "Error de validación",
                    validation.Message),

                NotFoundException notFound => (
                    StatusCodes.Status404NotFound,
                    "Recurso no encontrado",
                    notFound.Message),

                ConflictException conflict => (
                    StatusCodes.Status409Conflict,
                    "Conflicto",
                    conflict.Message),

                UnauthorizedException unauthorized => (
                    StatusCodes.Status401Unauthorized,
                    "No autorizado",
                    unauthorized.Message),

                ForbiddenException forbidden => (
                    StatusCodes.Status403Forbidden,
                    "Acceso denegado",
                    forbidden.Message),

                AccountLockedException locked => (
                    StatusCodes.Status423Locked,
                    "Cuenta bloqueada temporalmente",
                    locked.Message),

                DbUpdateException => (
                    StatusCodes.Status409Conflict,
                    "Conflicto",
                    "La operación entra en conflicto con datos existentes."),

                _ => (
                    StatusCodes.Status500InternalServerError,
                    "Error interno del servidor",
                    _environment.IsDevelopment()
                        ? exception.Message
                        : "Ocurrió un error inesperado.")
            };
        }
    }
}
