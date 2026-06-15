namespace MeetingAssistant.Web.Models
{
    public class ApplicationUser
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? ProfilePicture { get; set; }
        public string? GoogleId { get; set; }
        public string? MicrosoftId { get; set; }
        public string? GoogleAccessToken { get; set; }
        public string? MicrosoftAccessToken { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLoginAt { get; set; }

        // Navigation properties
        public ICollection<Meeting> Meetings { get; set; } = new List<Meeting>();
        public ICollection<ActionItem> AssignedActionItems { get; set; } = new List<ActionItem>();
    }
}