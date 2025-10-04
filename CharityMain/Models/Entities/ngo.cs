using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CharityMain.Models.Entities
{
    public class NGO
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string OrganizationName { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Mission { get; set; }

        [StringLength(200)]
        public string? Website { get; set; }

        [StringLength(100)]
        public string? Address { get; set; }

        [StringLength(50)]
        public string? City { get; set; }

        [StringLength(50)]
        public string? Country { get; set; }

        [StringLength(20)]
        public string? PostalCode { get; set; }

        [StringLength(100)]
        [EmailAddress]
        public string? ContactEmail { get; set; }

        [StringLength(20)]
        public string? Phone { get; set; }

        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        public bool IsApproved { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [StringLength(200)]
        public string? LogoPath { get; set; }

        [StringLength(500)]
        public string? CoverImagePath { get; set; }

        [StringLength(200)]
        public string? Tagline { get; set; }

        // Social Media Links
        [StringLength(200)]
        public string? FacebookUrl { get; set; }

        [StringLength(200)]
        public string? TwitterUrl { get; set; }

        [StringLength(200)]
        public string? InstagramUrl { get; set; }

        [StringLength(200)]
        public string? LinkedInUrl { get; set; }

        // Organization Details
        public int? FoundingYear { get; set; }

        // Impact Statistics
        public int TotalVolunteersServed { get; set; } = 0;
        public int TotalProjectsCompleted { get; set; } = 0;
        public bool IsActive { get; set; } = true;

        // Navigation properties
        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; } = null!;

        public virtual ICollection<Opportunity> Opportunities { get; set; } = new List<Opportunity>();


        // ADD THIS NEW NAVIGATION PROPERTY FOR CAMPAIGNS:
        public virtual ICollection<Campaign> Campaigns { get; set; } = new List<Campaign>();
    }
}