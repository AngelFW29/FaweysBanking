using FaweysBankingApp.Core.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApi.Handlers
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;
        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            var (status, title, type, detail) = Map(exception);

            if (status == StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(exception, "Unhandled exception. TraceId: {TraceId}", httpContext.TraceIdentifier);
            }
            else
            {
                _logger.LogWarning("Business exception {ExceptionType}. TraceId: {TraceId}",
                    exception.GetType().Name, httpContext.TraceIdentifier);
            }

            var problem = new ProblemDetails
            {
                Status = status,
                Title = title,
                Type = type,
                Detail = detail,
                Instance = httpContext.Request.Path
            };
            problem.Extensions["message"] = detail;
            problem.Extensions["traceId"] = httpContext.TraceIdentifier;

            if (exception is RequestValidationException validation)
                problem.Extensions["errors"] = validation.Errors;

            if (exception is HighRiskConflictException highRisk)
            {
                problem.Extensions["riskType"] = highRisk.RiskType;
                problem.Extensions["currentDebt"] = highRisk.CurrentDebt;
                problem.Extensions["projectedDebt"] = highRisk.ProjectedDebt;
                problem.Extensions["averageDebt"] = highRisk.AverageDebt;
            }

            httpContext.Response.StatusCode = status;
            await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken);

            return true;
        }

        #region Private configuration
        private static (int Status, string Title, string Type, string Detail) Map(Exception exception) =>
            exception switch
            {
                UnauthorizedException e => (StatusCodes.Status401Unauthorized, "No autorizado",
                    "https://www.rfc-editor.org/rfc/rfc9110#section-15.5.2", e.Message),
                ForbiddenException e => (StatusCodes.Status403Forbidden, "Acceso denegado",
                    "https://www.rfc-editor.org/rfc/rfc9110#section-15.5.4", e.Message),
                NotFoundException e => (StatusCodes.Status404NotFound, "Recurso no encontrado",
                    "https://www.rfc-editor.org/rfc/rfc9110#section-15.5.5", e.Message),
                ConflictException e => (StatusCodes.Status409Conflict, "Conflicto",
                    "https://www.rfc-editor.org/rfc/rfc9110#section-15.5.10", e.Message),
                BusinessException e => (StatusCodes.Status400BadRequest, "Solicitud inválida",
                    "https://www.rfc-editor.org/rfc/rfc9110#section-15.5.1", e.Message),
                _ => (StatusCodes.Status500InternalServerError, "Error interno del servidor",
                    "https://www.rfc-editor.org/rfc/rfc9110#section-15.6.1", UnexpectedErrorMessage)
            };
        private const string UnexpectedErrorMessage = "Ocurrió un error inesperado. Intente nuevamente más tarde.";
        #endregion
    }
}
