using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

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

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;

        // Navigation properties (will work once DB is manually created)
        public virtual ICollection<Application> Applications { get; set; } = new List<Application>();
    }
}