using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CharityMain.Models.Entities
{
    public class Application
    {
        public int Id { get; set; }

        [Required]
        public int OpportunityId { get; set; }

        [Required]
        public string VolunteerId { get; set; } = string.Empty;

        public DateTime ApplicationDate { get; set; } = DateTime.UtcNow;
        public ApplicationStatus Status { get; set; } = ApplicationStatus.Pending;

        [StringLength(500)]
        public string? Comments { get; set; }

        public DateTime? ApprovedAt { get; set; }
        public string? ApprovedBy { get; set; }

        // === PERSONAL INFORMATION ===
        public DateTime? DateOfBirth { get; set; }

        [StringLength(20)]
        public string? Gender { get; set; }

        [StringLength(50)]
        public string? Nationality { get; set; }

        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [StringLength(200)]
        public string? Address { get; set; }

        [StringLength(50)]
        public string? City { get; set; }

        [StringLength(50)]
        public string? Country { get; set; }

        [StringLength(20)]
        public string? PostalCode { get; set; }

        // === EMERGENCY CONTACT ===
        [StringLength(100)]
        public string? EmergencyContactName { get; set; }

        [StringLength(20)]
        public string? EmergencyContactPhone { get; set; }

        [StringLength(50)]
        public string? EmergencyContactRelation { get; set; }

        // === SKILLS & EXPERIENCE ===
        [StringLength(500)]
        public string? LanguagesSpoken { get; set; }

        [StringLength(100)]
        public string? EducationLevel { get; set; }

        [StringLength(100)]
        public string? EducationField { get; set; }

        [StringLength(100)]
        public string? Institution { get; set; }

        [StringLength(1000)]
        public string? WorkExperience { get; set; }

        [StringLength(1000)]
        public string? VolunteerExperience { get; set; }

        [StringLength(500)]
        public string? SpecialSkills { get; set; }

        [StringLength(500)]
        public string? TechnicalSkills { get; set; }

        // === MOTIVATION ===
        [StringLength(1000)]
        public string? WhyInterested { get; set; }

        [StringLength(1000)]
        public string? WhatHopeToGain { get; set; }

        [StringLength(500)]
        public string? AreasOfInterest { get; set; }

        // === AVAILABILITY ===
        [StringLength(200)]
        public string? AvailabilityDays { get; set; }

        [StringLength(200)]
        public string? AvailabilityTimes { get; set; }

        [StringLength(100)]
        public string? CommitmentDuration { get; set; }

        public DateTime? PreferredStartDate { get; set; }

        public bool CanTravel { get; set; } = false;
        public bool HasDriversLicense { get; set; } = false;
        public bool HasVehicle { get; set; } = false;

        // === BACKGROUND & LEGAL ===
        public bool BackgroundCheckConsent { get; set; } = false;

        [StringLength(1000)]
        public string? CriminalHistoryDisclosure { get; set; }

        [StringLength(500)]
        public string? HealthInformation { get; set; }

        // === FILES & DOCUMENTS ===
        [StringLength(500)]
        public string? ResumeFilePath { get; set; }

        [StringLength(2000)]
        public string? CoverLetter { get; set; }

        [StringLength(500)]
        public string? PhotoFilePath { get; set; }

        [StringLength(500)]
        public string? SocialMediaLinks { get; set; }

        // ORIGINAL Navigation properties ONLY (keep these)
        [ForeignKey("OpportunityId")]
        public virtual Opportunity Opportunity { get; set; } = null!;

        [ForeignKey("VolunteerId")]
        public virtual ApplicationUser Volunteer { get; set; } = null!;

        public virtual ICollection<VolunteerHour> VolunteerHours { get; set; } = new List<VolunteerHour>();
    }

    public enum ApplicationStatus
    {
        Pending,
        Approved,
        Rejected,
        Withdrawn
    }
}