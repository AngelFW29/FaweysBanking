
namespace FaweysBankingApp.Core.Application.Exceptions
{
    public class BusinessException : Exception
    {
        public BusinessException(string message) : base(message) { }
    }

    public class UnauthorizedException : BusinessException
    {
        public UnauthorizedException(string message) : base(message) { }
    }

    public class ForbiddenException : BusinessException
    {
        public ForbiddenException(string message) : base(message) { }
    }

    public class NotFoundException : BusinessException
    {
        public NotFoundException(string message) : base(message) { }
    }

    public class ConflictException : BusinessException
    {
        public ConflictException(string message) : base(message) { }
    }

    public class RequestValidationException : BusinessException
    {
        public IReadOnlyList<string> Errors { get; }

        public RequestValidationException(IReadOnlyList<string> errors) : base("Se encontraron errores de validación en la solicitud.")
        {
            Errors = errors;
        }
    }
}