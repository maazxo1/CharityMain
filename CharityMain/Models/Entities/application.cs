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

        // Navigation properties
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