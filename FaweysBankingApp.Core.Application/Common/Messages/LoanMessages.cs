namespace FaweysBankingApp.Core.Application.Common.Messages
{
    public static class LoanMessages
    {
        public const string ClientRequired =
            "Debe seleccionar un cliente para continuar.";

        public const string ClientNotFound =
            "El cliente seleccionado no existe.";

        public const string ClientInactive =
            "Solo se puede asignar préstamos a clientes activos.";

        public const string ClientHasActiveLoan =
            "Este cliente ya tiene un préstamo activo asignado.";

        public const string ClientNotFoundByIdCard =
            "No existe un cliente registrado con esta cédula.";

        public const string ClientWithoutLoans =
            "Este cliente no tiene préstamos registrados.";

        public const string NoLoansFound =
            "No se encontraron préstamos con los criterios seleccionados.";

        public const string TermRequired =
            "El plazo del préstamo es requerido.";

        public const string TermInvalid =
            "El plazo seleccionado no es válido.";

        public const string AmountRequired =
            "El monto a prestar es requerido.";

        public const string AmountMustBePositive =
            "El monto a prestar debe ser mayor que cero.";

        public const string RateRequired =
            "La tasa de interés anual es requerida.";

        public const string RateCannotBeNegative =
            "La tasa de interés anual no puede ser negativa.";

        public const string LoanNotFound =
            "El préstamo seleccionado no existe.";

        public const string LoanNotActive =
            "Solo se puede modificar la tasa de interés de préstamos activos.";

        public const string NoFutureInstallments =
            "No existen cuotas futuras pendientes para recalcular.";

        public const string NoPrimaryAccount =
            "El cliente no tiene una cuenta de ahorro principal activa para recibir el desembolso del préstamo.";

        public const string HighRiskCurrent =
            "Este cliente se considera de alto riesgo, ya que su deuda actual supera el promedio del sistema.";

        public const string HighRiskProjected =
            "Asignar este préstamo convertirá al cliente en un cliente de alto riesgo, ya que su deuda superará el umbral promedio del sistema.";

        public const string NotificationFailedAfterAssignment =
            "El préstamo fue creado correctamente, pero no fue posible enviar el correo de notificación.";

        public const string NotificationFailedAfterRateUpdate =
            "La tasa de interés fue actualizada correctamente, pero no fue posible enviar el correo de notificación.";

        public const string ApprovedEmailSubject =
            "Préstamo aprobado";

        public const string RateUpdatedEmailSubject =
            "Actualización de tasa de interés de préstamo";
    }
}
