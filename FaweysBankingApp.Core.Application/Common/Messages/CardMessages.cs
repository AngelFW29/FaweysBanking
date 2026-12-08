namespace FaweysBankingApp.Core.Application.Common.Messages
{
    public static class CardMessages
    {
        public const string ClientRequired =
            "Debe seleccionar un cliente para continuar.";

        public const string ClientInactive =
            "Solo se puede asignar tarjetas de crédito a clientes activos.";
        public const string ClientNotFound =
            "El cliente seleccionado no existe.";
        public const string ClientNotFoundByIdCard =
            "No existe un cliente registrado con esta cédula.";

        public const string ClientWithoutCards =
            "Este cliente no tiene tarjetas de crédito registradas.";
        public const string CreditLimitRequired =
            "El límite de crédito es requerido.";

        public const string CreditLimitMustBePositive =
            "El límite de crédito debe ser mayor que cero.";
        public const string CardLimitRequired =
            "El límite de la tarjeta es requerido.";

        public const string CardLimitMustBePositive =
            "El límite de la tarjeta debe ser mayor que cero.";

        public const string CardLimitBelowDebt =
            "El límite de la tarjeta no puede ser inferior al monto adeudado actualmente.";
        public const string CardNotFound =
            "La tarjeta seleccionada no existe.";

        public const string CardCannotBeModified =
            "No se puede modificar una tarjeta cancelada.";
        public const string CardAlreadyCancelled =
            "La tarjeta seleccionada ya se encuentra cancelada.";

        public const string NoCardsFound =
            "No se encontraron tarjetas de crédito con los criterios seleccionados.";

        public const string CannotCancelWithDebt =
            "Para cancelar esta tarjeta, el cliente debe saldar la totalidad de la deuda pendiente.";

        public const string NotificationFailedAfterAssignment =
            "La tarjeta fue creada correctamente, pero no fue posible enviar el correo de notificación.";

        public const string NotificationFailedAfterLimitUpdate =
            "El límite fue actualizado correctamente, pero no fue posible enviar el correo de notificación.";

        public static string CancelConfirmation(string lastFourDigits)
            => $"¿Está seguro que desea cancelar la tarjeta {lastFourDigits}?";

        public const string AssignedEmailSubject =
            "Nueva tarjeta de crédito asignada";

        public const string LimitUpdatedEmailSubject =
            "Modificación de límite de tarjeta";
    }
}
