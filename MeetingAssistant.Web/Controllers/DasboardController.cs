using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MeetingAssistant.Web.Data;

namespace MeetingAssistant.Web.Controllers
{
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth", new { sessionExpired = true });

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return RedirectToAction("Login", "Auth", new { sessionExpired = true });

            var upcomingMeetings = await _context.Meetings
                .Where(m => m.OrganizerId == userId && m.ScheduledAt >= DateTime.UtcNow)
                .OrderBy(m => m.ScheduledAt)
                .Take(5)
                .ToListAsync();

            var pastMeetings = await _context.Meetings
                .Where(m => m.OrganizerId == userId && m.ScheduledAt < DateTime.UtcNow)
                .OrderByDescending(m => m.ScheduledAt)
                .Take(5)
                .ToListAsync();

            var actionItems = await _context.ActionItems
                .Where(a => a.Meeting.OrganizerId == userId &&
                       a.Status == Models.ActionItemStatus.Pending)
                .Include(a => a.Meeting)
                .Take(5)
                .ToListAsync();

            ViewBag.UserName = user.FullName;
            ViewBag.UserEmail = user.Email;
            ViewBag.ProfilePicture = user.ProfilePicture;
            ViewBag.UpcomingMeetings = upcomingMeetings;
            ViewBag.PastMeetings = pastMeetings;
            ViewBag.ActionItems = actionItems;

            return View();
        }

        public async Task<IActionResult> Analytics()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            // Meeting stats
            var totalMeetings = await _context.Meetings
                .CountAsync(m => m.OrganizerId == userId);

            var upcomingCount = await _context.Meetings
                .CountAsync(m => m.OrganizerId == userId && m.Status == Models.MeetingStatus.Upcoming);

            var completedCount = await _context.Meetings
                .CountAsync(m => m.OrganizerId == userId && m.Status == Models.MeetingStatus.Completed);

            var cancelledCount = await _context.Meetings
                .CountAsync(m => m.OrganizerId == userId && m.Status == Models.MeetingStatus.Cancelled);

            // Transcript stats
            var totalTranscripts = await _context.Transcripts
                .CountAsync(t => t.Meeting.OrganizerId == userId);

            var processedTranscripts = await _context.Transcripts
                .CountAsync(t => t.Meeting.OrganizerId == userId && t.IsProcessed);

            // Action item stats
            var totalActionItems = await _context.ActionItems
                .CountAsync(a => a.Meeting.OrganizerId == userId);

            var pendingItems = await _context.ActionItems
                .CountAsync(a => a.Meeting.OrganizerId == userId && a.Status == Models.ActionItemStatus.Pending);

            var inProgressItems = await _context.ActionItems
                .CountAsync(a => a.Meeting.OrganizerId == userId && a.Status == Models.ActionItemStatus.InProgress);

            var completedItems = await _context.ActionItems
                .CountAsync(a => a.Meeting.OrganizerId == userId && a.Status == Models.ActionItemStatus.Completed);

            // Meetings by month (last 6 months)
            var sixMonthsAgo = DateTime.UtcNow.AddMonths(-6);
            var meetingsByMonth = await _context.Meetings
                .Where(m => m.OrganizerId == userId && m.ScheduledAt >= sixMonthsAgo)
                .GroupBy(m => new { m.ScheduledAt.Year, m.ScheduledAt.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
                .OrderBy(g => g.Year).ThenBy(g => g.Month)
                .ToListAsync();

            // Calendar source stats
            var googleMeetings = await _context.Meetings
                .CountAsync(m => m.OrganizerId == userId && m.CalendarProvider == "Google");

            var microsoftMeetings = await _context.Meetings
                .CountAsync(m => m.OrganizerId == userId && m.CalendarProvider == "Microsoft");

            var manualMeetings = totalMeetings - googleMeetings - microsoftMeetings;

            ViewBag.TotalMeetings = totalMeetings;
            ViewBag.UpcomingCount = upcomingCount;
            ViewBag.CompletedCount = completedCount;
            ViewBag.CancelledCount = cancelledCount;
            ViewBag.TotalTranscripts = totalTranscripts;
            ViewBag.ProcessedTranscripts = processedTranscripts;
            ViewBag.TotalActionItems = totalActionItems;
            ViewBag.PendingItems = pendingItems;
            ViewBag.InProgressItems = inProgressItems;
            ViewBag.CompletedItems = completedItems;
            ViewBag.GoogleMeetings = googleMeetings;
            ViewBag.MicrosoftMeetings = microsoftMeetings;
            ViewBag.ManualMeetings = manualMeetings;
            ViewBag.MeetingsByMonth = meetingsByMonth.Select(m => new
            {
                Label = new DateTime(m.Year, m.Month, 1).ToString("MMM yyyy"),
                Count = m.Count
            }).ToList();

            return View();
        }
    }
}