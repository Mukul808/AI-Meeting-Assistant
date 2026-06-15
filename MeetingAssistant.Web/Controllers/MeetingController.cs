using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MeetingAssistant.Web.Data;
using MeetingAssistant.Web.Models;

namespace MeetingAssistant.Web.Controllers
{
    public class MeetingController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MeetingController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Meeting
        public async Task<IActionResult> Index(string? search, string? status, string? sort)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var query = _context.Meetings
                .Where(m => m.OrganizerId == userId);

            // Search
            if (!string.IsNullOrEmpty(search))
                query = query.Where(m => m.Title.Contains(search) ||
                                    (m.Description != null && m.Description.Contains(search)));

            // Filter by status
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<MeetingStatus>(status, out var meetingStatus))
                query = query.Where(m => m.Status == meetingStatus);

            // Sort
            query = sort switch
            {
                "date_asc" => query.OrderBy(m => m.ScheduledAt),
                "date_desc" => query.OrderByDescending(m => m.ScheduledAt),
                "title_asc" => query.OrderBy(m => m.Title),
                "title_desc" => query.OrderByDescending(m => m.Title),
                _ => query.OrderByDescending(m => m.ScheduledAt)
            };

            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.Sort = sort;
            ViewBag.TotalCount = await query.CountAsync();

            var meetings = await query.ToListAsync();
            return View(meetings);
        }

        // GET: /Meeting/Create
        public IActionResult Create()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            return View();
        }

        // POST: /Meeting/Create
        [HttpPost]
        public async Task<IActionResult> Create(string title, string description, DateTime scheduledAt, string? meetingUrl)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var meeting = new Meeting
            {
                Title = title,
                Description = description,
                ScheduledAt = scheduledAt,
                MeetingUrl = meetingUrl,
                OrganizerId = userId.Value,
                Status = MeetingStatus.Upcoming
            };

            _context.Meetings.Add(meeting);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        // POST: /Meeting/CreateFromParts
        [HttpPost]
        public async Task<IActionResult> CreateFromParts(string title, string description, string meetingDate, string meetingTime, string? meetingUrl)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var scheduledAt = DateTime.Parse($"{meetingDate}T{meetingTime}");

            var meeting = new Meeting
            {
                Title = title,
                Description = description,
                ScheduledAt = scheduledAt,
                MeetingUrl = meetingUrl,
                OrganizerId = userId.Value,
                Status = MeetingStatus.Upcoming
            };

            _context.Meetings.Add(meeting);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        // GET: /Meeting/Details/5
        public async Task<IActionResult> Details(int id)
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

            return View(meeting);
        }

        // POST: /Meeting/Delete/5
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var meeting = await _context.Meetings
                .FirstOrDefaultAsync(m => m.Id == id && m.OrganizerId == userId);

            if (meeting != null)
            {
                _context.Meetings.Remove(meeting);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }

        // GET: /Meeting/ExportSummaryPdf/5
        public async Task<IActionResult> ExportSummaryPdf(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var meeting = await _context.Meetings
                .Include(m => m.Summary)
                .Include(m => m.ActionItems)
                .Include(m => m.Organizer)
                .FirstOrDefaultAsync(m => m.Id == id && m.OrganizerId == userId);

            if (meeting == null || meeting.Summary == null)
                return NotFound();

            var pdfService = HttpContext.RequestServices
                .GetRequiredService<MeetingAssistant.Web.Services.PdfExportService>();

            var actionItemTitles = meeting.ActionItems
                .Select(a => $"{a.Title} — {a.Description}")
                .ToList();

            var pdfBytes = pdfService.GenerateMeetingSummaryPdf(
                meeting.Title,
                meeting.ScheduledAt.ToString("dddd, MMMM dd yyyy"),
                meeting.Organizer?.FullName ?? "Unknown",
                meeting.Summary.SummaryText,
                meeting.Summary.KeyDecisions ?? "",
                actionItemTitles
            );

            return File(pdfBytes, "application/pdf",
                $"Meeting_Summary_{meeting.Title.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd}.pdf");
        }
    }
}