using System.ComponentModel.DataAnnotations;

namespace CharityMain.Models.Entities
{
    public class SystemSettings
    {
        [Key]
        public int Id { get; set; }

        // General Settings
        [Required]
        [MaxLength(200)]
        public string SystemName { get; set; } = "NGO Volunteer Management System";

        [Required]
        [EmailAddress]
        [MaxLength(100)]
        public string AdminEmail { get; set; } = "admin@charity.com";

        [Required]
        [EmailAddress]
        [MaxLength(100)]
        public string SupportEmail { get; set; } = "support@charity.com";

        [MaxLength(100)]
        public string TimeZone { get; set; } = "UTC+05:00 - Pakistan Standard Time";

        // Email Settings
        [MaxLength(200)]
        public string? SmtpServer { get; set; } = "smtp.gmail.com";

        public int SmtpPort { get; set; } = 587;

        [MaxLength(200)]
        public string? SmtpUsername { get; set; }

        [MaxLength(500)]
        public string? SmtpPassword { get; set; }

        public bool EnableSSL { get; set; } = true;

        // Notification Settings
        public bool EnableEmailNotifications { get; set; } = true;
        public bool NGOApprovalNotifications { get; set; } = true;
        public bool NewUserRegistrationNotifications { get; set; } = true;
        public bool NewOpportunityNotifications { get; set; } = false;
        public bool SystemAlerts { get; set; } = true;

        // Security Settings
        public int MinimumPasswordLength { get; set; } = 6;
        public bool RequireDigitInPassword { get; set; } = true;
        public bool RequireUppercaseLetter { get; set; } = false;
        public bool RequireSpecialCharacter { get; set; } = false;
        public int SessionTimeout { get; set; } = 30;

        // System Maintenance
        public DateTime? LastBackupDate { get; set; }
        public bool MaintenanceMode { get; set; } = false;

        public DateTime LastUpdated { get; set; } = DateTime.Now;
    }
}