using FaweysBankingApp.Core.Application.Behaviors;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Features.Account.Commands;
using FluentAssertions;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Unit.Tests.Behaviors
{
    public class ValidationBehaviorTests
    {
        private static readonly JwtResponseDto Response = new() { Jwt = "jwt-token" };
        private static (RequestHandlerDelegate<JwtResponseDto> Next, Func<bool> WasCalled) NewNext()
        {
            var called = false;
            RequestHandlerDelegate<JwtResponseDto> next = _ =>
            {
                called = true;
                return Task.FromResult(Response);
            };

            return (next, () => called);
        }

        [Fact]
        public async Task Handle_NoValidators_CallsNext()
        {
            var behavior = new ValidationBehavior<LoginCommand, JwtResponseDto>(
                Array.Empty<IValidator<LoginCommand>>());
            var (next, wasCalled) = NewNext();

            var result = await behavior.Handle(new LoginCommand(null, null), next, CancellationToken.None);

            result.Should().BeSameAs(Response);
            wasCalled().Should().BeTrue();
        }

        [Fact]
        public async Task Handle_ValidRequest_CallsNext()
        {
            var behavior = new ValidationBehavior<LoginCommand, JwtResponseDto>(
                new IValidator<LoginCommand>[] { new LoginCommandValidator() });
            var (next, wasCalled) = NewNext();

            var result = await behavior.Handle(new LoginCommand("admin", "123P@$$word!"), next, CancellationToken.None);

            result.Should().BeSameAs(Response);
            wasCalled().Should().BeTrue();
        }

        [Fact]
        public async Task Handle_InvalidRequest_ThrowsWithAllErrorsAndDoesNotCallNext()
        {
            var behavior = new ValidationBehavior<LoginCommand, JwtResponseDto>(
                new IValidator<LoginCommand>[] { new LoginCommandValidator() });
            var (next, wasCalled) = NewNext();

            Func<Task> act = () => behavior.Handle(new LoginCommand(null, null), next, CancellationToken.None);

            var exception = await act.Should().ThrowAsync<RequestValidationException>();
            exception.Which.Errors.Should().BeEquivalentTo("El campo userName es obligatorio.", "El campo password es obligatorio.");
            wasCalled().Should().BeFalse();
        }

        [Fact]
        public async Task Handle_SeveralValidators_MergesErrorsWithoutDuplicates()
        {
            var extra = new InlineValidator<LoginCommand>();
            extra.RuleFor(x => x.UserName).NotEmpty().WithMessage("El campo userName es obligatorio.");
            extra.RuleFor(x => x.Password).NotEmpty().WithMessage("Mensaje adicional.");
            var behavior = new ValidationBehavior<LoginCommand, JwtResponseDto>(
                new IValidator<LoginCommand>[] { new LoginCommandValidator(), extra });
            var (next, _) = NewNext();

            Func<Task> act = () => behavior.Handle(new LoginCommand(null, null), next, CancellationToken.None);

            var exception = await act.Should().ThrowAsync<RequestValidationException>();
            exception.Which.Errors.Should().BeEquivalentTo(
                "El campo userName es obligatorio.",
                "El campo password es obligatorio.",
                "Mensaje adicional.");
        }
    }
}