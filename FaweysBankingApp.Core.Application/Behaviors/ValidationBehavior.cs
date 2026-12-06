using FaweysBankingApp.Core.Application.Exceptions;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Behaviors
{
    public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        private readonly IEnumerable<IValidator<TRequest>> _validators;
        public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
        {
            _validators = validators;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            if (_validators.Any())
            {
                var context = new ValidationContext<TRequest>(request);
                var results = await Task.WhenAll(_validators.Select(v => v.ValidateAsync(context, cancellationToken)));

                var errors = results
                    .SelectMany(r => r.Errors)
                    .Select(f => f.ErrorMessage)
                    .Distinct()
                    .ToList();

                if (errors.Count > 0)
                    throw new RequestValidationException(errors);
            }

            return await next();
        }
    }
}