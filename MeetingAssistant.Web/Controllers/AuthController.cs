using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using MeetingAssistant.Web.Data;
using MeetingAssistant.Web.Models;
using System.Security.Claims;

namespace MeetingAssistant.Web.Controllers
{
    public class AuthController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AuthController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Auth/Login
        public IActionResult Login(string? returnUrl = null, bool sessionExpired = false)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Dashboard");

            ViewBag.ReturnUrl = returnUrl;
            ViewBag.SessionExpired = sessionExpired;
            return View();
        }

        // POST: /Auth/LoginWithGoogle
        public IActionResult LoginWithGoogle(string? returnUrl = null)
        {
            var properties = new AuthenticationProperties
            {
                RedirectUri = Url.Action("GoogleCallback", "Auth", new { returnUrl })
            };
            properties.Items["scope"] = "openid email profile https://www.googleapis.com/auth/calendar.readonly";
            return Challenge(properties, "Google");
        }

        // GET: /Auth/GoogleCallback
        public async Task<IActionResult> GoogleCallback(string? returnUrl = null)
        {
            var result = await HttpContext.AuthenticateAsync("Cookies");
            if (!result.Succeeded)
                return RedirectToAction("Login");

            // Get access token
            var accessToken = result.Properties?.GetTokenValue("access_token");
            await SaveOrUpdateUser(result.Principal, "Google", accessToken);

            return RedirectToAction("Index", "Dashboard");
        }

        // POST: /Auth/LoginWithMicrosoft
        public IActionResult LoginWithMicrosoft(string? returnUrl = null)
        {
            var properties = new AuthenticationProperties
            {
                RedirectUri = Url.Action("MicrosoftCallback", "Auth", new { returnUrl })
            };
            return Challenge(properties, "Microsoft");
        }

        // GET: /Auth/MicrosoftCallback
        public async Task<IActionResult> MicrosoftCallback(string? returnUrl = null)
        {
            var result = await HttpContext.AuthenticateAsync("Cookies");
            if (!result.Succeeded)
                return RedirectToAction("Login");

            // Get access token
            var accessToken = result.Properties?.GetTokenValue("access_token");
            await SaveOrUpdateUser(result.Principal, "Microsoft", accessToken);

            return RedirectToAction("Index", "Dashboard");
        }

        // GET: /Auth/Logout
        public async Task<IActionResult> Logout(bool sessionExpired = false)
        {
            await HttpContext.SignOutAsync("Cookies");
            HttpContext.Session.Clear();
            return RedirectToAction("Login", new { sessionExpired });
        }

        private async Task SaveOrUpdateUser(ClaimsPrincipal principal, string provider, string? accessToken = null)
        {
            var email = principal.FindFirstValue(ClaimTypes.Email) ?? "";
            var name = principal.FindFirstValue(ClaimTypes.Name) ?? "";
            var providerId = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            var picture = principal.FindFirstValue("picture");

            var user = _context.Users.FirstOrDefault(u => u.Email == email);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    Email = email,
                    FullName = name,
                    ProfilePicture = picture,
                    CreatedAt = DateTime.UtcNow
                };

                if (provider == "Google")
                {
                    user.GoogleId = providerId;
                    user.GoogleAccessToken = accessToken;
                }
                else
                {
                    user.MicrosoftId = providerId;
                    user.MicrosoftAccessToken = accessToken;
                }

                _context.Users.Add(user);
            }
            else
            {
                user.LastLoginAt = DateTime.UtcNow;
                user.FullName = name;
                if (provider == "Google")
                {
                    user.GoogleId = providerId;
                    user.GoogleAccessToken = accessToken;
                }
                else
                {
                    user.MicrosoftId = providerId;
                    user.MicrosoftAccessToken = accessToken;
                }
            }

            await _context.SaveChangesAsync();

            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("UserName", user.FullName);
            HttpContext.Session.SetString("UserEmail", user.Email);
        }
    }
}