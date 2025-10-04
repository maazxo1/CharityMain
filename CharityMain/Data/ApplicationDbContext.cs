using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using CharityMain.Models.Entities;

namespace CharityMain.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<NGO> NGOs { get; set; } = null!;
        public DbSet<Opportunity> Opportunities { get; set; } = null!;
        public DbSet<Application> Applications { get; set; } = null!;
        public DbSet<VolunteerHour> VolunteerHours { get; set; } = null!;
        public DbSet<UserRolesSummary> UserRolesSummary { get; set; } = null!;
        public DbSet<SystemSettings> SystemSettings { get; set; }
        public DbSet<Campaign> Campaigns { get; set; }
        public DbSet<Donation> Donations { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configure relationships with NO CASCADE delete to avoid cycles
            builder.Entity<NGO>()
                .HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Opportunity>()
                .HasOne(o => o.NGO)
                .WithMany(n => n.Opportunities)
                .HasForeignKey(o => o.NGOId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Application>()
                .HasOne(a => a.Opportunity)
                .WithMany(o => o.Applications)
                .HasForeignKey(a => a.OpportunityId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Application>()
                .HasOne(a => a.Volunteer)
                .WithMany(u => u.Applications)
                .HasForeignKey(a => a.VolunteerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<VolunteerHour>()
                .HasOne(v => v.Application)
                .WithMany(a => a.VolunteerHours)
                .HasForeignKey(v => v.ApplicationId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}