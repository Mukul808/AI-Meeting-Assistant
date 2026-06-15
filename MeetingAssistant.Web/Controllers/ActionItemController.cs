using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MeetingAssistant.Web.Data;
using MeetingAssistant.Web.Models;

namespace MeetingAssistant.Web.Controllers
{
    public class ActionItemController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ActionItemController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /ActionItem
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var actionItems = await _context.ActionItems
                .Include(a => a.Meeting)
                .Where(a => a.Meeting.OrganizerId == userId)
                .OrderBy(a => a.Status)
                .ThenBy(a => a.DueDate)
                .ToListAsync();

            return View(actionItems);
        }

        // POST: /ActionItem/UpdateStatus
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, ActionItemStatus status)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var item = await _context.ActionItems
                .Include(a => a.Meeting)
                .FirstOrDefaultAsync(a => a.Id == id && a.Meeting.OrganizerId == userId);

            if (item != null)
            {
                item.Status = status;
                if (status == ActionItemStatus.Completed)
                    item.CompletedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }

        // POST: /ActionItem/Delete
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var item = await _context.ActionItems
                .Include(a => a.Meeting)
                .FirstOrDefaultAsync(a => a.Id == id && a.Meeting.OrganizerId == userId);

            if (item != null)
            {
                _context.ActionItems.Remove(item);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }
    }
}