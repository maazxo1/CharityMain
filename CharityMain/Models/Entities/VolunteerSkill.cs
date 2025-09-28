using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CharityMain.Models.Entities
{
    public class VolunteerSkill
    {
        public int Id { get; set; }

        [Required]
        public int ApplicationId { get; set; }

        [StringLength(50)]
        public string? SkillCategory { get; set; } // 'Technical', 'Language', 'Professional', 'Personal'

        [Required]
        [StringLength(100)]
        public string SkillName { get; set; } = string.Empty;

        [StringLength(20)]
        public string? ProficiencyLevel { get; set; } // 'Beginner', 'Intermediate', 'Advanced', 'Expert'

        public int? YearsExperience { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("ApplicationId")]
        public virtual Application Application { get; set; } = null!;
    }
}