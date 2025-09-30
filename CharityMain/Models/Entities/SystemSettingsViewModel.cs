using System.ComponentModel.DataAnnotations;

namespace CharityMain.Models.ViewModels
{
    public class GeneralSettingsViewModel
    {
        [Required]
        public string SystemName { get; set; }

        [Required]
        [EmailAddress]
        public string AdminEmail { get; set; }

        [Required]
        [EmailAddress]
        public string SupportEmail { get; set; }

        [Required]
        public string TimeZone { get; set; }
    }

    public class EmailSettingsViewModel
    {
        public string SmtpServer { get; set; }
        public int SmtpPort { get; set; }
        public string SmtpUsername { get; set; }
        public string SmtpPassword { get; set; }
        public bool EnableSSL { get; set; }
    }

    public class NotificationSettingsViewModel
    {
        public bool EnableEmailNotifications { get; set; }
        public bool NGOApprovalNotifications { get; set; }
        public bool NewUserRegistrationNotifications { get; set; }
        public bool NewOpportunityNotifications { get; set; }
        public bool SystemAlerts { get; set; }
    }

    public class SecuritySettingsViewModel
    {
        [Range(6, 20)]
        public int MinimumPasswordLength { get; set; }
        public bool RequireDigitInPassword { get; set; }
        public bool RequireUppercaseLetter { get; set; }
        public bool RequireSpecialCharacter { get; set; }

        [Range(5, 120)]
        public int SessionTimeout { get; set; }
    }
}