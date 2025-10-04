using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CharityMain.Models.Entities
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        // PROFILE FIELDS
        [StringLength(200)]
        public string? Address { get; set; }

        [StringLength(100)]
        public string? City { get; set; }

        [StringLength(100)]
        public string? Country { get; set; }

        [StringLength(500)]
        public string? Skills { get; set; }

        [StringLength(500)]
        public string? Interests { get; set; }

        [StringLength(1000)]
        public string? Bio { get; set; }


        [StringLength(20)]
        public string? PostalCode { get; set; }

        public bool IsProfilePublic { get; set; } = true;

        public bool EmailNotificationsEnabled { get; set; } = true;

        // IMPORTANT: Use [Column(TypeName = "nvarchar(max)")] for base64 images
        [Column(TypeName = "nvarchar(max)")]
        public string? ProfilePicture { get; set; }

        [Column(TypeName = "nvarchar(max)")]
        public string? CoverPhoto { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;

        // Navigation properties
        public virtual ICollection<Application> Applications { get; set; } = new List<Application>();
    }
}