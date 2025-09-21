using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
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

        [Required]
        [StringLength(500)]
        public string Mission { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Website { get; set; }

        [Required]
        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string City { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Country { get; set; } = string.Empty;

        [StringLength(10)]
        public string? PostalCode { get; set; }

        public bool IsApproved { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties - exclude from validation
        [ForeignKey("UserId")]
        [ValidateNever]  // Add this attribute
        public virtual ApplicationUser User { get; set; } = null!;

        [ValidateNever]  // Add this attribute
        public virtual ICollection<Opportunity> Opportunities { get; set; } = new List<Opportunity>();
    }
}