namespace MeetingAssistant.Web.Models
{
    public class Transcript
    {
        public int Id { get; set; }
        public string Content { get; set; } = string.Empty;
        public string? FileName { get; set; }
        public long? FileSizeBytes { get; set; }
        public TranscriptSource Source { get; set; } = TranscriptSource.FileUpload;
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
        public bool IsProcessed { get; set; } = false;

        // Foreign Key
        public int MeetingId { get; set; }
        public Meeting Meeting { get; set; } = null!;
    }

    public enum TranscriptSource
    {
        FileUpload,
        ZoomAPI,
        TeamsAPI,
        Manual
    }
}