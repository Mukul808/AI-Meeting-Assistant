namespace MeetingAssistant.Web.Models
{
    public class MeetingSummary
    {
        public int Id { get; set; }
        public string SummaryText { get; set; } = string.Empty;
        public string? KeyDecisions { get; set; }
        public string? NextSteps { get; set; }
        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
        public string? AiModel { get; set; } // which model generated it

        // Foreign Key
        public int MeetingId { get; set; }
        public Meeting Meeting { get; set; } = null!;
    }
}