using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CharityMain.Models.Entities
{
    public class Opportunity
    {
        public int Id { get; set; }

        [Required]
        public int NGOId { get; set; }

        [Required]
        [StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(500)]
        public string? RequiredSkills { get; set; }

        [Required]
        [StringLength(100)]
        public string Location { get; set; } = string.Empty;

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public int MaxVolunteers { get; set; }
        public int CurrentVolunteers { get; set; } = 0;

        public OpportunityStatus Status { get; set; } = OpportunityStatus.Active;

        // NEW PROPERTIES - Added manually to database
        [StringLength(100)]
        public string? Category { get; set; }

        public bool IsUrgent { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("NGOId")]
        public virtual NGO NGO { get; set; } = null!;
        public virtual ICollection<Application> Applications { get; set; } = new List<Application>();
    }

    public enum OpportunityStatus
    {
        Active,
        Inactive,
        Completed,
        Cancelled
    }
}