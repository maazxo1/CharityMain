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

        // UPDATED: Changed from RequiredSkills to SkillsRequired to match view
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

        [StringLength(100)]
        public string? Category { get; set; }

        public bool IsUrgent { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // NEW PROPERTIES - Add these to match the view requirements
        [StringLength(100)]
        public string? TimeSlot { get; set; }

        [StringLength(300)]
        public string? Requirements { get; set; }

        [StringLength(200)]
        public string? Benefits { get; set; }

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