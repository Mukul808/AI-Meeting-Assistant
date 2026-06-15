using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MeetingAssistant.Web.Data;
using MeetingAssistant.Web.Models;
using MeetingAssistant.Web.Services;

namespace MeetingAssistant.Web.Controllers
{
    public class AiController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AiService _aiService;
        private readonly EmailService _emailService;

        public AiController(ApplicationDbContext context, AiService aiService, EmailService emailService)
        {
            _context = context;
            _aiService = aiService;
            _emailService = emailService;
        }

        // GET: /Ai/Analyse/5
        public async Task<IActionResult> Analyse(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var meeting = await _context.Meetings
                .Include(m => m.Transcript)
                .Include(m => m.Summary)
                .Include(m => m.ActionItems)
                .FirstOrDefaultAsync(m => m.Id == id && m.OrganizerId == userId);

            if (meeting == null)
                return NotFound();

            if (meeting.Transcript == null)
                return RedirectToAction("Details", "Meeting", new { id });

            ViewBag.Meeting = meeting;
            return View();
        }

        // POST: /Ai/Process
        [HttpPost]
        public async Task<IActionResult> Process(int meetingId, string action, string? query)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var meeting = await _context.Meetings
                .Include(m => m.Transcript)
                .Include(m => m.Summary)
                .Include(m => m.ActionItems)
                .FirstOrDefaultAsync(m => m.Id == meetingId && m.OrganizerId == userId);

            if (meeting == null || meeting.Transcript == null)
                return NotFound();

            // Get current user for email
            var user = await _context.Users.FindAsync(userId);
            var transcript = meeting.Transcript.Content;

            try
            {
                switch (action)
                {
                    case "summarize":
                        var summaryText = await _aiService.SummarizeTranscriptAsync(transcript);
                        var decisions = await _aiService.ExtractKeyDecisionsAsync(transcript);

                        if (meeting.Summary != null)
                            _context.MeetingSummaries.Remove(meeting.Summary);

                        var summary = new MeetingSummary
                        {
                            MeetingId = meetingId,
                            SummaryText = summaryText,
                            KeyDecisions = decisions,
                            GeneratedAt = DateTime.UtcNow,
                            AiModel = "gpt-3.5-turbo"
                        };
                        _context.MeetingSummaries.Add(summary);
                        meeting.Transcript.IsProcessed = true;
                        await _context.SaveChangesAsync();

                        // Send summary email
                        if (user != null)
                        {
                            try
                            {
                                await _emailService.SendMeetingSummaryAsync(
                                    user.Email, user.FullName,
                                    meeting.Title, summaryText, decisions);
                            }
                            catch { /* Email failure shouldn't break the app */ }
                        }

                        TempData["Success"] = "Meeting summarized successfully! Summary sent to your email.";
                        break;

                    case "extract":
                        var actionItems = await _aiService.ExtractActionItemsAsync(transcript);

                        _context.ActionItems.RemoveRange(meeting.ActionItems);

                        foreach (var item in actionItems)
                        {
                            _context.ActionItems.Add(new ActionItem
                            {
                                MeetingId = meetingId,
                                Title = item.Title,
                                Description = $"Assigned to: {item.AssigneeName}",
                                Status = ActionItemStatus.Pending,
                                CreatedAt = DateTime.UtcNow
                            });
                        }

                        meeting.Transcript.IsProcessed = true;
                        await _context.SaveChangesAsync();

                        TempData["Success"] = $"{actionItems.Count} action items extracted!";
                        break;

                    case "both":
                        var bothSummary = await _aiService.SummarizeTranscriptAsync(transcript);
                        var bothDecisions = await _aiService.ExtractKeyDecisionsAsync(transcript);
                        var bothItems = await _aiService.ExtractActionItemsAsync(transcript);

                        if (meeting.Summary != null)
                            _context.MeetingSummaries.Remove(meeting.Summary);

                        _context.MeetingSummaries.Add(new MeetingSummary
                        {
                            MeetingId = meetingId,
                            SummaryText = bothSummary,
                            KeyDecisions = bothDecisions,
                            GeneratedAt = DateTime.UtcNow,
                            AiModel = "gpt-3.5-turbo"
                        });

                        _context.ActionItems.RemoveRange(meeting.ActionItems);
                        foreach (var item in bothItems)
                        {
                            _context.ActionItems.Add(new ActionItem
                            {
                                MeetingId = meetingId,
                                Title = item.Title,
                                Description = $"Assigned to: {item.AssigneeName}",
                                Status = ActionItemStatus.Pending,
                                CreatedAt = DateTime.UtcNow
                            });
                        }

                        meeting.Transcript.IsProcessed = true;
                        await _context.SaveChangesAsync();

                        // Send summary email
                        if (user != null)
                        {
                            try
                            {
                                await _emailService.SendMeetingSummaryAsync(
                                    user.Email, user.FullName,
                                    meeting.Title, bothSummary, bothDecisions);
                            }
                            catch { /* Email failure shouldn't break the app */ }
                        }

                        TempData["Success"] = "Summary and action items generated! Summary sent to your email.";
                        break;

                    case "query":
                        if (!string.IsNullOrEmpty(query))
                        {
                            var answer = await _aiService.QueryTranscriptAsync(transcript, query);
                            TempData["QueryAnswer"] = answer;
                            TempData["QueryQuestion"] = query;
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"AI Error: {ex.Message}";
            }

            return RedirectToAction("Analyse", new { id = meetingId });
        }

        // POST: /Ai/SendReminder
        [HttpPost]
        public async Task<IActionResult> SendReminder(int actionItemId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var item = await _context.ActionItems
                .Include(a => a.Meeting)
                .FirstOrDefaultAsync(a => a.Id == actionItemId);

            var user = await _context.Users.FindAsync(userId);

            if (item != null && user != null && item.DueDate.HasValue)
            {
                try
                {
                    await _emailService.SendActionItemReminderAsync(
                        user.Email, user.FullName,
                        item.Title, item.Meeting?.Title ?? "Unknown Meeting",
                        item.DueDate.Value);

                    TempData["Success"] = "Reminder email sent!";
                }
                catch (Exception ex)
                {
                    TempData["Error"] = $"Failed to send email: {ex.Message}";
                }
            }

            return RedirectToAction("Index", "ActionItem");
        }
    }
}