using FluentValidation;

namespace FaweysBankingApp.Core.Application.Features.HermesPay.Commands;

public sealed class ProcessPaymentCommandValidator : AbstractValidator<ProcessPaymentCommand>
{
    public ProcessPaymentCommandValidator()
    {
        RuleFor(x => x.CommerceId).GreaterThan(0);

        RuleFor(x => x.Payment).NotNull();
        When(x => x.Payment is not null, () =>
        {
            RuleFor(x => x.Payment.CardNumber)
                .NotEmpty().WithMessage("El número de tarjeta es requerido.")
                .Length(16).WithMessage("El número de tarjeta debe tener 16 dígitos.")
                .Matches("^[0-9]+$").WithMessage("El número de tarjeta solo admite dígitos.");

            RuleFor(x => x.Payment.Cvc)
                .NotEmpty().WithMessage("El CVC es requerido.")
                .Length(3).WithMessage("El CVC debe tener 3 dígitos.")
                .Matches("^[0-9]{3}$").WithMessage("El CVC solo admite 3 dígitos numéricos.");

            RuleFor(x => x.Payment.MonthExpirationCard).NotEmpty().Matches("^[0-9]{1,2}$");
            RuleFor(x => x.Payment.YearExpirationCard).NotEmpty().Matches("^[0-9]{2,4}$");
            RuleFor(x => x.Payment.TransactionAmount).GreaterThan(0)
                .WithMessage("El monto debe ser mayor que cero.");
        });
    }
}