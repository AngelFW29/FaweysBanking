using System.Globalization;
using System.Net;
using System.Text;
using FaweysBankingApp.Core.Application.Common.Messages;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;

namespace FaweysBankingApp.Core.Application.Common.Emails
{
    public static class CardEmailBuilder
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public static CardEmailContent BuildAssigned(
            CreditCardDto card,
            string clientFullName,
            DateTime assignedAt)
        {
            ArgumentNullException.ThrowIfNull(card);

            string greeting = WebUtility.HtmlEncode(clientFullName.Trim());

            StringBuilder body = new();
            body.AppendLine($"<p>Hola {greeting},</p>");
            body.AppendLine("<p>Se ha asignado una nueva tarjeta de crédito a su cuenta.</p>");
            body.AppendLine($"<p>Tarjeta terminada en: {card.LastFourDigits}</p>");
            body.AppendLine($"<p>Límite aprobado: {FormatMoney(card.CreditLimit)}</p>");
            body.AppendLine($"<p>Fecha de expiración: {WebUtility.HtmlEncode(card.ExpirationDate)}</p>");
            body.AppendLine($"<p>Fecha de asignación: {FormatDate(assignedAt)}</p>");
            body.AppendLine("<p>Por seguridad, no comparta la información de su tarjeta con terceros.</p>");

            return new CardEmailContent(CardMessages.AssignedEmailSubject, body.ToString());
        }

        public static CardEmailContent BuildLimitUpdated(
            CreditCardDto card,
            string clientFullName,
            DateTime changedAt)
        {
            ArgumentNullException.ThrowIfNull(card);

            string greeting = WebUtility.HtmlEncode(clientFullName.Trim());

            StringBuilder body = new();
            body.AppendLine($"<p>Hola {greeting},</p>");
            body.AppendLine(
                $"<p>El límite de su tarjeta de crédito terminada en {card.LastFourDigits} ha sido actualizado.</p>");
            body.AppendLine($"<p>Nuevo límite aprobado: {FormatMoney(card.CreditLimit)}</p>");
            body.AppendLine($"<p>Fecha de modificación: {FormatDate(changedAt)}</p>");
            body.AppendLine(
                "<p>Si usted no reconoce esta modificación, comuníquese con la entidad bancaria.</p>");

            return new CardEmailContent(CardMessages.LimitUpdatedEmailSubject, body.ToString());
        }

        private static string FormatMoney(decimal amount)
            => "RD$" + amount.ToString("N2", Invariant);

        private static string FormatDate(DateTime value)
            => value.ToString("dd/MM/yyyy", Invariant);
    }
}
