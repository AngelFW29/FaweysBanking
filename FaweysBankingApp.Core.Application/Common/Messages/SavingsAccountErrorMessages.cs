namespace FaweysBankingApp.Core.Application.Common.Messages
{
    public static class SavingsAccountErrorMessages
    {
        public const string AccountNotFound =
            "La cuenta seleccionada no existe.";

        public const string AccountAlreadyCancelled =
            "La cuenta seleccionada ya se encuentra cancelada.";

        public const string PrimaryAccountCannotBeCancelled =
            "Las cuentas principales no pueden ser canceladas.";

        public const string ClientWithoutActivePrimaryAccount =
            "No es posible cancelar la cuenta porque el cliente no tiene una cuenta principal activa para recibir los fondos.";
        public const string ClientAlreadyHasActivePrimaryAccount =
            "El cliente ya tiene una cuenta de ahorro principal activa.";
    }
}