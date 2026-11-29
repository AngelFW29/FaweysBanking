namespace FaweysBankingApp.Core.Domain.Settings
{
    public class MailSettings
    {
        public const string SectionName = "MailSettings";

        public string SmtpHost { get; set; } = string.Empty;
        public int SmtpPort { get; set; }
        public string SmtpUser { get; set; } = string.Empty;
        public string SmtpPass { get; set; } = string.Empty;
        public string EmailFrom { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty; 
    }
}
