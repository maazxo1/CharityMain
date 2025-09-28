using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CharityMain.Models.Entities
{
    public class ApplicationReference
    {
        public int Id { get; set; }

        [Required]
        public int ApplicationId { get; set; }

        [Required]
        [StringLength(100)]
        public string ReferenceName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? ReferenceTitle { get; set; }

        [StringLength(100)]
        public string? ReferenceOrganization { get; set; }

        [StringLength(20)]
        public string? ReferencePhone { get; set; }

        [StringLength(100)]
        [EmailAddress]
        public string? ReferenceEmail { get; set; }

        [StringLength(100)]
        public string? ReferenceRelation { get; set; }

        public int? YearsKnown { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("ApplicationId")]
        public virtual Application Application { get; set; } = null!;
    }
}