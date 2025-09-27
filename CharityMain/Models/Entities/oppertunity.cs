using System;
using System.Collections.Generic;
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
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [Column("Description")]
        public string Description { get; set; } = string.Empty;

        [MaxLength(150)]
        public string? ShortDescription { get; set; }

        public string? FullDescription { get; set; }
        public string? CoverImagePath { get; set; }

        // FIXED: Make nullable to handle NULL database values
        public string? RequiredSkills { get; set; }

        public int MinVolunteers { get; set; } = 1;

        [Required]
        public int MaxVolunteers { get; set; }

        public int CurrentVolunteers { get; set; } = 0;

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        public string? TimeCommitment { get; set; }
        public string? TimeSlot { get; set; }
        public string? Benefits { get; set; }
        public string? Requirements { get; set; }
        public bool IsUrgent { get; set; } = false;

        [Required]
        [MaxLength(200)]
        public string Location { get; set; } = string.Empty;

        public bool IsRemote { get; set; } = false;

        // FIXED: Make nullable to handle NULL database values
        public string? Category { get; set; }

        public OpportunityStatus Status { get; set; } = OpportunityStatus.Active;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public bool IsActive { get; set; } = true;

        [ForeignKey("NGOId")]
        public virtual NGO NGO { get; set; } = null!;

        public virtual ICollection<Application> Applications { get; set; } = new List<Application>();
    }

    public enum OpportunityStatus
    {
        Active,
        Closed,
        Completed,
        Cancelled
    }
}