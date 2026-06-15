using Microsoft.AspNetCore.Mvc;
using MeetingAssistant.Web.Services;

namespace MeetingAssistant.Web.Controllers
{
    public class CalendarController : Controller
    {
        private readonly MeetingCalendarService _calendarService;

        public CalendarController(MeetingCalendarService calendarService)
        {
            _calendarService = calendarService;
        }

        // POST: /Calendar/SyncGoogle
        [HttpPost]
        public async Task<IActionResult> SyncGoogle()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            try
            {
                var meetings = await _calendarService.SyncGoogleCalendarAsync(userId.Value);
                TempData["Success"] = $"✅ Successfully synced {meetings.Count} meetings from Google Calendar!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"❌ Google Calendar sync failed: {ex.Message}";
            }

            return RedirectToAction("Index", "Meeting");
        }

        // POST: /Calendar/SyncMicrosoft
        [HttpPost]
        public async Task<IActionResult> SyncMicrosoft()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            try
            {
                var meetings = await _calendarService.SyncMicrosoftCalendarAsync(userId.Value);
                TempData["Success"] = $"✅ Successfully synced {meetings.Count} meetings from Microsoft Calendar!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"❌ Microsoft Calendar sync failed: {ex.Message}";
            }

            return RedirectToAction("Index", "Meeting");
        }
    }
}