namespace MeetingAssistant.Web.Models
{
    public class ActionItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public ActionItemStatus Status { get; set; } = ActionItemStatus.Pending;
        public DateTime? DueDate { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAt { get; set; }

        // Foreign Keys
        public int MeetingId { get; set; }
        public Meeting Meeting { get; set; } = null!;
        public int? AssignedToId { get; set; }
        public ApplicationUser? AssignedTo { get; set; }
    }

    public enum ActionItemStatus
    {
        Pending,
        InProgress,
        Completed,
        Cancelled
    }
}