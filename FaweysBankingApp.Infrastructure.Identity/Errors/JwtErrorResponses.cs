using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApp.Infrastructure.Identity.Errors
{
    internal static class JwtErrorResponses
    {
        public const string UnauthorizedMessage = "No tiene autorización para acceder a este recurso.";
        public const string ForbiddenMessage = "Acceso denegado. No tiene permisos para utilizar este recurso.";

        public static Task WriteAsync(HttpContext context, int status, string title, string type, string detail)
        {
            context.Response.StatusCode = status;

            var problem = new ProblemDetails
            {
                Status = status,
                Title = title,
                Type = type,
                Detail = detail,
                Instance = context.Request.Path
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;

            return context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
        }
    }
}