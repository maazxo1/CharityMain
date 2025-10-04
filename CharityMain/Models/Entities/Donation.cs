using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CharityMain.Models.Entities
{
    public class Donation
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string DonorId { get; set; }

        [ForeignKey("DonorId")]
        public ApplicationUser Donor { get; set; }

        [Required]
        public int CampaignId { get; set; }

        [ForeignKey("CampaignId")]
        public Campaign Campaign { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [MaxLength(500)]
        public string? Message { get; set; }

        public bool IsAnonymous { get; set; } = false;

        public bool IsRecurring { get; set; } = false;

        [MaxLength(50)]
        public string? RecurringFrequency { get; set; }

        [MaxLength(100)]
        public string PaymentMethod { get; set; }

        [MaxLength(100)]
        public string? TransactionId { get; set; }

        public string PaymentStatus { get; set; } = "Completed";

        public DateTime DonatedAt { get; set; } = DateTime.Now;

        public bool ReceiptSent { get; set; } = false;
    }
}