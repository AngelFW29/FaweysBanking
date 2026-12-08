using System.Globalization;
using System.Net;
using System.Text;
using FaweysBankingApp.Core.Application.Common.Messages;
using FaweysBankingApp.Core.Application.Dtos.Loan;

namespace FaweysBankingApp.Core.Application.Common.Emails
{
    public static class LoanEmailBuilder
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public static LoanEmailContent BuildApproved(
            LoanDto loan,
            string clientFullName,
            decimal monthlyPayment)
        {
            ArgumentNullException.ThrowIfNull(loan);

            string greeting = WebUtility.HtmlEncode(clientFullName.Trim());

            StringBuilder body = new();
            body.AppendLine($"<p>Hola {greeting},</p>");
            body.AppendLine("<p>Su préstamo ha sido aprobado correctamente.</p>");
            body.AppendLine($"<p>Número de préstamo: {WebUtility.HtmlEncode(loan.LoanNumber)}</p>");
            body.AppendLine($"<p>Monto aprobado: {FormatMoney(loan.CapitalAmount)}</p>");
            body.AppendLine($"<p>Plazo: {loan.TermInMonths} meses</p>");
            body.AppendLine($"<p>Tasa de interés anual: {FormatRate(loan.AnnualInterestRate)}%</p>");
            body.AppendLine($"<p>Cuota mensual: {FormatMoney(monthlyPayment)}</p>");
            body.AppendLine(
                "<p>El monto aprobado ha sido depositado en su cuenta de ahorro principal.</p>");

            return new LoanEmailContent(LoanMessages.ApprovedEmailSubject, body.ToString());
        }

        public static LoanEmailContent BuildRateUpdated(
            LoanDto loan,
            string clientFullName,
            decimal nextInstallmentAmount,
            DateTime nextDueDate)
        {
            ArgumentNullException.ThrowIfNull(loan);

            string greeting = WebUtility.HtmlEncode(clientFullName.Trim());

            StringBuilder body = new();
            body.AppendLine($"<p>Hola {greeting},</p>");
            body.AppendLine(
                $"<p>La tasa de interés de su préstamo {WebUtility.HtmlEncode(loan.LoanNumber)} ha sido actualizada.</p>");
            body.AppendLine($"<p>Nueva tasa de interés anual: {FormatRate(loan.AnnualInterestRate)}%</p>");
            body.AppendLine($"<p>Nuevo valor de la próxima cuota: {FormatMoney(nextInstallmentAmount)}</p>");
            body.AppendLine($"<p>Fecha de vencimiento de la próxima cuota: {FormatDate(nextDueDate)}</p>");
            body.AppendLine(
                "<p>Esta modificación aplica únicamente a las cuotas futuras pendientes.</p>");

            return new LoanEmailContent(LoanMessages.RateUpdatedEmailSubject, body.ToString());
        }

        private static string FormatMoney(decimal amount)
            => "RD$" + amount.ToString("N2", Invariant);

        private static string FormatRate(decimal rate)
            => rate.ToString("0.####", Invariant);

        private static string FormatDate(DateTime value)
            => value.ToString("dd/MM/yyyy", Invariant);
    }
}
