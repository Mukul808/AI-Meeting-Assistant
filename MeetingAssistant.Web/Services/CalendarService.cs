using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using MeetingAssistant.Web.Data;
using MeetingAssistant.Web.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace MeetingAssistant.Web.Services
{
    public class MeetingCalendarService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;

        public MeetingCalendarService(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public async Task<List<Meeting>> SyncGoogleCalendarAsync(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null || string.IsNullOrEmpty(user.GoogleAccessToken))
                throw new Exception("Google account not connected or access token missing.");

            var credential = GoogleCredential.FromAccessToken(user.GoogleAccessToken);
            var service = new CalendarService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "MeetingAssistant"
            });

            var request = service.Events.List("primary");
            request.TimeMinDateTimeOffset = DateTimeOffset.UtcNow;
            request.TimeMaxDateTimeOffset = DateTimeOffset.UtcNow.AddDays(30);
            request.SingleEvents = true;
            request.OrderBy = EventsResource.ListRequest.OrderByEnum.StartTime;
            request.MaxResults = 20;

            var events = await request.ExecuteAsync();
            var syncedMeetings = new List<Meeting>();

            foreach (var ev in events.Items)
            {
                if (ev.Start?.DateTime == null) continue;

                var existing = await _context.Meetings
                    .FirstOrDefaultAsync(m => m.CalendarEventId == ev.Id && m.OrganizerId == userId);

                if (existing != null) continue;

                var meeting = new Meeting
                {
                    Title = ev.Summary ?? "Untitled Meeting",
                    Description = ev.Description,
                    ScheduledAt = ev.Start.DateTime.Value,
                    EndedAt = ev.End?.DateTime,
                    MeetingUrl = ev.HangoutLink ?? ev.Location,
                    OrganizerId = userId,
                    Status = MeetingStatus.Upcoming,
                    CalendarEventId = ev.Id,
                    CalendarProvider = "Google",
                    CreatedAt = DateTime.UtcNow
                };

                _context.Meetings.Add(meeting);
                syncedMeetings.Add(meeting);
            }

            await _context.SaveChangesAsync();
            return syncedMeetings;
        }

        public async Task<List<Meeting>> SyncMicrosoftCalendarAsync(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null || string.IsNullOrEmpty(user.MicrosoftAccessToken))
                throw new Exception("Microsoft account not connected or access token missing.");

            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", user.MicrosoftAccessToken);

            var startTime = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            var endTime = DateTime.UtcNow.AddDays(30).ToString("yyyy-MM-ddTHH:mm:ssZ");

            var url = $"https://graph.microsoft.com/v1.0/me/calendarview?startDateTime={startTime}&endDateTime={endTime}&$top=20&$orderby=start/dateTime";

            var response = await httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                throw new Exception($"Microsoft Graph API error: {response.StatusCode}");

            var json = await response.Content.ReadAsStringAsync();
            var data = JsonDocument.Parse(json);
            var syncedMeetings = new List<Meeting>();

            if (!data.RootElement.TryGetProperty("value", out var eventsArray))
                return syncedMeetings;

            foreach (var ev in eventsArray.EnumerateArray())
            {
                try
                {
                    var eventId = ev.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;
                    var subject = ev.TryGetProperty("subject", out var subjectProp) ? subjectProp.GetString() : "Untitled Meeting";

                    // Safely get start datetime
                    DateTime? startDate = null;
                    if (ev.TryGetProperty("start", out var startProp) &&
                        startProp.TryGetProperty("dateTime", out var startDtProp))
                    {
                        if (DateTime.TryParse(startDtProp.GetString(), out var parsedStart))
                            startDate = parsedStart;
                    }

                    if (startDate == null) continue;

                    // Safely get end datetime
                    DateTime? endDate = null;
                    if (ev.TryGetProperty("end", out var endProp) &&
                        endProp.TryGetProperty("dateTime", out var endDtProp))
                    {
                        if (DateTime.TryParse(endDtProp.GetString(), out var parsedEnd))
                            endDate = parsedEnd;
                    }

                    // Safely get meeting URL
                    string? meetingUrl = null;
                    if (ev.TryGetProperty("onlineMeeting", out var omProp) &&
                        omProp.ValueKind == JsonValueKind.Object &&
                        omProp.TryGetProperty("joinUrl", out var joinUrlProp))
                    {
                        meetingUrl = joinUrlProp.GetString();
                    }

                    // Safely get location
                    if (meetingUrl == null &&
                        ev.TryGetProperty("location", out var locProp) &&
                        locProp.ValueKind == JsonValueKind.Object &&
                        locProp.TryGetProperty("displayName", out var locNameProp))
                    {
                        meetingUrl = locNameProp.GetString();
                    }

                    if (eventId == null) continue;

                    var existing = await _context.Meetings
                        .FirstOrDefaultAsync(m => m.CalendarEventId == eventId && m.OrganizerId == userId);

                    if (existing != null) continue;

                    var meeting = new Meeting
                    {
                        Title = subject ?? "Untitled Meeting",
                        ScheduledAt = startDate.Value,
                        EndedAt = endDate,
                        MeetingUrl = meetingUrl,
                        OrganizerId = userId,
                        Status = MeetingStatus.Upcoming,
                        CalendarEventId = eventId,
                        CalendarProvider = "Microsoft",
                        CreatedAt = DateTime.UtcNow
                    };

                    _context.Meetings.Add(meeting);
                    syncedMeetings.Add(meeting);
                }
                catch
                {
                    continue;
                }
            }

            await _context.SaveChangesAsync();
            return syncedMeetings;
        }
    }
}