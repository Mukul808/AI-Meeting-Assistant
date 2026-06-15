namespace MeetingAssistant.Web.Models
{
    public class MeetingParticipant
    {
        public int Id { get; set; }
        public int MeetingId { get; set; }
        public Meeting Meeting { get; set; } = null!;
        public int UserId { get; set; }
        public ApplicationUser User { get; set; } = null!;
        public ParticipantRole Role { get; set; } = ParticipantRole.Attendee;
        public bool HasJoined { get; set; } = false;
    }

    public enum ParticipantRole
    {
        Organizer,
        Attendee,
        Guest
    }
}