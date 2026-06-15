using Microsoft.EntityFrameworkCore;
using MeetingAssistant.Web.Models;

namespace MeetingAssistant.Web.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<ApplicationUser> Users { get; set; }
        public DbSet<Meeting> Meetings { get; set; }
        public DbSet<MeetingParticipant> MeetingParticipants { get; set; }
        public DbSet<Transcript> Transcripts { get; set; }
        public DbSet<MeetingSummary> MeetingSummaries { get; set; }
        public DbSet<ActionItem> ActionItems { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // User
            modelBuilder.Entity<ApplicationUser>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // Meeting -> Organizer (restrict delete to avoid cascade conflict)
            modelBuilder.Entity<Meeting>()
                .HasOne(m => m.Organizer)
                .WithMany(u => u.Meetings)
                .HasForeignKey(m => m.OrganizerId)
                .OnDelete(DeleteBehavior.Restrict);

            // MeetingParticipant -> Meeting
            modelBuilder.Entity<MeetingParticipant>()
                .HasOne(mp => mp.Meeting)
                .WithMany(m => m.Participants)
                .HasForeignKey(mp => mp.MeetingId)
                .OnDelete(DeleteBehavior.Cascade);

            // MeetingParticipant -> User
            modelBuilder.Entity<MeetingParticipant>()
                .HasOne(mp => mp.User)
                .WithMany()
                .HasForeignKey(mp => mp.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Transcript -> Meeting (one-to-one)
            modelBuilder.Entity<Transcript>()
                .HasOne(t => t.Meeting)
                .WithOne(m => m.Transcript)
                .HasForeignKey<Transcript>(t => t.MeetingId)
                .OnDelete(DeleteBehavior.Cascade);

            // MeetingSummary -> Meeting (one-to-one)
            modelBuilder.Entity<MeetingSummary>()
                .HasOne(s => s.Meeting)
                .WithOne(m => m.Summary)
                .HasForeignKey<MeetingSummary>(s => s.MeetingId)
                .OnDelete(DeleteBehavior.Cascade);

            // ActionItem -> Meeting
            modelBuilder.Entity<ActionItem>()
                .HasOne(a => a.Meeting)
                .WithMany(m => m.ActionItems)
                .HasForeignKey(a => a.MeetingId)
                .OnDelete(DeleteBehavior.Cascade);

            // ActionItem -> AssignedTo User
            modelBuilder.Entity<ActionItem>()
                .HasOne(a => a.AssignedTo)
                .WithMany(u => u.AssignedActionItems)
                .HasForeignKey(a => a.AssignedToId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}