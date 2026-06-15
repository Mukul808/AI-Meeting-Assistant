using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MeetingAssistant.Web.Data;
using MeetingAssistant.Web.Models;
using DocumentFormat.OpenXml.Packaging;
using UglyToad.PdfPig;

namespace MeetingAssistant.Web.Controllers
{
    public class TranscriptController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TranscriptController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Transcript
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var transcripts = await _context.Transcripts
                .Include(t => t.Meeting)
                .Where(t => t.Meeting.OrganizerId == userId)
                .OrderByDescending(t => t.UploadedAt)
                .ToListAsync();

            return View(transcripts);
        }

        // GET: /Transcript/Upload/5
        public async Task<IActionResult> Upload(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var meeting = await _context.Meetings
                .FirstOrDefaultAsync(m => m.Id == id && m.OrganizerId == userId);

            if (meeting == null)
                return NotFound();

            ViewBag.Meeting = meeting;
            return View();
        }

        // POST: /Transcript/UploadFile
        [HttpPost]
        public async Task<IActionResult> UploadFile(int meetingId, IFormFile? file, string? manualText)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var meeting = await _context.Meetings
                .FirstOrDefaultAsync(m => m.Id == meetingId && m.OrganizerId == userId);

            if (meeting == null)
                return NotFound();

            string content = "";
            string? fileName = null;
            long? fileSize = null;
            var source = TranscriptSource.Manual;

            if (file != null && file.Length > 0)
            {
                fileName = file.FileName;
                fileSize = file.Length;
                source = TranscriptSource.FileUpload;

                // Validate file size (max 20MB)
                if (file.Length > 20 * 1024 * 1024)
                {
                    ViewBag.Error = "File too large. Maximum file size is 20MB.";
                    ViewBag.Meeting = meeting;
                    return View("Upload");
                }

                var extension = Path.GetExtension(file.FileName).ToLower();

                if (extension == ".txt" || extension == ".vtt")
                {
                    using var reader = new StreamReader(file.OpenReadStream());
                    content = await reader.ReadToEndAsync();
                }
                else if (extension == ".docx")
                {
                    using var stream = file.OpenReadStream();
                    using var doc = WordprocessingDocument.Open(stream, false);
                    var body = doc.MainDocumentPart?.Document?.Body;
                    content = body?.InnerText ?? "";
                }
                else if (extension == ".pdf")
                {
                    using var stream = file.OpenReadStream();
                    using var pdf = PdfDocument.Open(stream);
                    var text = new System.Text.StringBuilder();
                    foreach (var page in pdf.GetPages())
                        text.AppendLine(string.Join(" ", page.GetWords()));
                    content = text.ToString();
                }
                else
                {
                    ViewBag.Error = "Only .txt, .vtt, .docx, or .pdf files are supported.";
                    ViewBag.Meeting = meeting;
                    return View("Upload");
                }

                // Validate word count (max 8000 words)
                var wordCount = content.Split(new char[] { ' ', '\n', '\r', '\t' },
                    StringSplitOptions.RemoveEmptyEntries).Length;
                if (wordCount > 8000)
                {
                    ViewBag.Error = $"Transcript too long. Maximum is 8,000 words. Your file has {wordCount:N0} words.";
                    ViewBag.Meeting = meeting;
                    return View("Upload");
                }
            }
            else if (!string.IsNullOrWhiteSpace(manualText))
            {
                content = manualText;
                source = TranscriptSource.Manual;

                // Validate word count for manual text too
                var wordCount = manualText.Split(new char[] { ' ', '\n', '\r', '\t' },
                    StringSplitOptions.RemoveEmptyEntries).Length;
                if (wordCount > 8000)
                {
                    ViewBag.Error = $"Transcript too long. Maximum is 8,000 words. Your text has {wordCount:N0} words.";
                    ViewBag.Meeting = meeting;
                    return View("Upload");
                }
            }
            else
            {
                ViewBag.Error = "Please upload a file or paste transcript text.";
                ViewBag.Meeting = meeting;
                return View("Upload");
            }

            // Remove existing transcript if any
            var existing = await _context.Transcripts
                .FirstOrDefaultAsync(t => t.MeetingId == meetingId);
            if (existing != null)
                _context.Transcripts.Remove(existing);

            var transcript = new Transcript
            {
                MeetingId = meetingId,
                Content = content,
                FileName = fileName,
                FileSizeBytes = fileSize,
                Source = source,
                UploadedAt = DateTime.UtcNow,
                IsProcessed = false
            };

            _context.Transcripts.Add(transcript);

            // Update meeting status
            meeting.Status = MeetingStatus.Completed;
            await _context.SaveChangesAsync();

            // Show success message
            TempData["Success"] = "Transcript uploaded successfully!";
            return RedirectToAction("Details", "Meeting", new { id = meetingId });
        }

        // POST: /Transcript/IngestFromApi
        [HttpPost]
        public async Task<IActionResult> IngestFromApi([FromBody] ApiTranscriptRequest request)
        {
            if (string.IsNullOrEmpty(request.ApiKey) || request.ApiKey != "meetingassistant-api-key")
                return Unauthorized(new { error = "Invalid API key" });

            var meeting = await _context.Meetings
                .FirstOrDefaultAsync(m => m.Id == request.MeetingId);

            if (meeting == null)
                return NotFound(new { error = "Meeting not found" });

            // Validate word count
            var wordCount = request.Content.Split(new char[] { ' ', '\n', '\r', '\t' },
                StringSplitOptions.RemoveEmptyEntries).Length;
            if (wordCount > 8000)
                return BadRequest(new { error = $"Transcript too long. Maximum is 8,000 words. Your content has {wordCount:N0} words." });

            var existing = await _context.Transcripts
                .FirstOrDefaultAsync(t => t.MeetingId == request.MeetingId);
            if (existing != null)
                _context.Transcripts.Remove(existing);

            var source = request.Provider?.ToLower() switch
            {
                "zoom" => TranscriptSource.ZoomAPI,
                "teams" => TranscriptSource.TeamsAPI,
                _ => TranscriptSource.FileUpload
            };

            var transcript = new Transcript
            {
                MeetingId = request.MeetingId,
                Content = request.Content,
                FileName = $"{request.Provider}_transcript.txt",
                Source = source,
                UploadedAt = DateTime.UtcNow,
                IsProcessed = false
            };

            _context.Transcripts.Add(transcript);
            meeting.Status = MeetingStatus.Completed;
            await _context.SaveChangesAsync();

            return Ok(new { success = true, message = "Transcript ingested successfully", transcriptId = transcript.Id });
        }
    }

    public class ApiTranscriptRequest
    {
        public int MeetingId { get; set; }
        public string Content { get; set; } = string.Empty;
        public string? Provider { get; set; }
        public string? ApiKey { get; set; }
    }
}