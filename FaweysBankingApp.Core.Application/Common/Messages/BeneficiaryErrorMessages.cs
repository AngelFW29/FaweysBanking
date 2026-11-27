namespace FaweysBankingApp.Core.Application.Common.Messages
{
    public static class BeneficiaryErrorMessages
    {
        public const string AccountNotFound =
            "El número de cuenta ingresado no corresponde a una cuenta válida.";
        public const string AccountCancelled =
            "No puede agregar una cuenta cancelada como beneficiario.";
        public const string OwnAccount =
            "No puede agregar una cuenta propia como beneficiario. Utilice la opción Transferencia para mover fondos entre sus cuentas.";
        public const string AlreadyRegistered =
            "Esta cuenta ya se encuentra registrada como beneficiario.";
        public const string BeneficiaryNotFoundOrNotOwned =
            "El beneficiario indicado no existe o no pertenece al cliente autenticado.";
        public const string UpdateNotSupported =
            "La actualización de beneficiarios no está soportada.";
    }
}
