namespace MeetingAssistant.Web.Models
{
    public class Meeting
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime ScheduledAt { get; set; }
        public DateTime? EndedAt { get; set; }
        public string? MeetingUrl { get; set; }
        public MeetingStatus Status { get; set; } = MeetingStatus.Upcoming;
        public string? CalendarEventId { get; set; }
        public string? CalendarProvider { get; set; } // "Google" or "Microsoft"
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Foreign Key
        public int OrganizerId { get; set; }
        public ApplicationUser Organizer { get; set; } = null!;

        // Navigation properties
        public ICollection<MeetingParticipant> Participants { get; set; } = new List<MeetingParticipant>();
        public Transcript? Transcript { get; set; }
        public MeetingSummary? Summary { get; set; }
        public ICollection<ActionItem> ActionItems { get; set; } = new List<ActionItem>();
    }

    public enum MeetingStatus
    {
        Upcoming,
        InProgress,
        Completed,
        Cancelled
    }
}