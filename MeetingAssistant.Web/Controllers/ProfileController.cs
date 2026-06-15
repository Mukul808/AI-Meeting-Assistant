using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MeetingAssistant.Web.Data;
using MeetingAssistant.Web.Models;

namespace MeetingAssistant.Web.Controllers
{
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProfileController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Profile
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return RedirectToAction("Login", "Auth");

            // Get user stats
            var totalMeetings = await _context.Meetings
                .CountAsync(m => m.OrganizerId == userId);

            var completedMeetings = await _context.Meetings
                .CountAsync(m => m.OrganizerId == userId && m.Status == MeetingStatus.Completed);

            var totalTranscripts = await _context.Transcripts
                .CountAsync(t => t.Meeting.OrganizerId == userId);

            var totalActionItems = await _context.ActionItems
                .CountAsync(a => a.Meeting.OrganizerId == userId);

            var completedActionItems = await _context.ActionItems
                .CountAsync(a => a.Meeting.OrganizerId == userId && a.Status == ActionItemStatus.Completed);

            ViewBag.User = user;
            ViewBag.TotalMeetings = totalMeetings;
            ViewBag.CompletedMeetings = completedMeetings;
            ViewBag.TotalTranscripts = totalTranscripts;
            ViewBag.TotalActionItems = totalActionItems;
            ViewBag.CompletedActionItems = completedActionItems;

            return View();
        }

        // POST: /Profile/Update
        [HttpPost]
        public async Task<IActionResult> Update(string fullName)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return RedirectToAction("Login", "Auth");

            if (!string.IsNullOrWhiteSpace(fullName))
            {
                user.FullName = fullName;
                await _context.SaveChangesAsync();

                // Update session
                HttpContext.Session.SetString("UserName", fullName);
                TempData["Success"] = "Profile updated successfully!";
            }

            return RedirectToAction("Index");
        }
    }
}