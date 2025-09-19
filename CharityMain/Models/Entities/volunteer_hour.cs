using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CharityMain.Models.Entities
{
    public class VolunteerHour
    {
        public int Id { get; set; }

        [Required]
        public int ApplicationId { get; set; }

        [Range(0.5, 24)]
        [Column(TypeName = "decimal(4,2)")]
        public decimal HoursLogged { get; set; }

        public DateTime ActivityDate { get; set; }

        [StringLength(300)]
        public string? Description { get; set; }

        public bool IsVerified { get; set; } = false;
        public string? VerifiedBy { get; set; }
        public DateTime? VerifiedAt { get; set; }

        // Navigation properties
        [ForeignKey("ApplicationId")]
        public virtual Application Application { get; set; } = null!;
    }
}