using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace MeetingAssistant.Web.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string toEmail, string toName, string subject, string htmlBody)
        {
            var senderEmail = _configuration["Email:SenderEmail"]!;
            var senderName = _configuration["Email:SenderName"]!;
            var appPassword = _configuration["Email:AppPassword"]!;

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(senderName, senderEmail));
            message.To.Add(new MailboxAddress(toName, toEmail));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder { HtmlBody = htmlBody };
            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync("smtp.gmail.com", 587, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(senderEmail, appPassword);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }

        public async Task SendActionItemReminderAsync(string toEmail, string toName,
            string taskTitle, string meetingTitle, DateTime dueDate)
        {
            var subject = $"⚡ Reminder: '{taskTitle}' is due tomorrow!";
            var html = $"""
                <!DOCTYPE html>
                <html>
                <body style="font-family: 'Segoe UI', sans-serif; background:#f0f2f5; padding:32px;">
                    <div style="max-width:560px; margin:0 auto; background:white; border-radius:16px; overflow:hidden; box-shadow:0 4px 20px rgba(0,0,0,0.1);">
                        <div style="background:linear-gradient(135deg,#667eea,#764ba2); padding:32px; text-align:center;">
                            <div style="font-size:2.5rem;">🤝</div>
                            <h1 style="color:white; margin:8px 0; font-size:1.5rem;">Meeting Assistant</h1>
                        </div>
                        <div style="padding:32px;">
                            <h2 style="color:#333; margin-bottom:8px;">Action Item Reminder</h2>
                            <p style="color:#666;">Hi <strong>{toName}</strong>,</p>
                            <p style="color:#666;">This is a reminder that the following action item is due <strong>tomorrow</strong>:</p>

                            <div style="background:#f8f9fa; border-radius:12px; padding:20px; margin:20px 0; border-left:4px solid #667eea;">
                                <div style="font-weight:700; color:#333; font-size:1.1rem;">⚡ {taskTitle}</div>
                                <div style="color:#888; margin-top:8px;">📅 From meeting: <strong>{meetingTitle}</strong></div>
                                <div style="color:#888; margin-top:4px;">🗓️ Due: <strong>{dueDate:dddd, MMMM dd yyyy}</strong></div>
                            </div>

                            <p style="color:#666;">Please make sure to complete this task on time.</p>

                            <div style="text-align:center; margin-top:24px;">
                                <a href="http://localhost:5108/ActionItem"
                                   style="background:linear-gradient(135deg,#667eea,#764ba2); color:white;
                                          padding:12px 32px; border-radius:10px; text-decoration:none;
                                          font-weight:600; display:inline-block;">
                                    View Action Items
                                </a>
                            </div>
                        </div>
                        <div style="background:#f8f9fa; padding:16px; text-align:center; color:#aaa; font-size:0.85rem;">
                            Meeting Assistant — Intelligent Meeting Management
                        </div>
                    </div>
                </body>
                </html>
                """;

            await SendEmailAsync(toEmail, toName, subject, html);
        }

        public async Task SendMeetingSummaryAsync(string toEmail, string toName,
            string meetingTitle, string summary, string keyDecisions)
        {
            var subject = $"📝 Meeting Summary: {meetingTitle}";
            var html = $"""
                <!DOCTYPE html>
                <html>
                <body style="font-family: 'Segoe UI', sans-serif; background:#f0f2f5; padding:32px;">
                    <div style="max-width:560px; margin:0 auto; background:white; border-radius:16px; overflow:hidden; box-shadow:0 4px 20px rgba(0,0,0,0.1);">
                        <div style="background:linear-gradient(135deg,#667eea,#764ba2); padding:32px; text-align:center;">
                            <div style="font-size:2.5rem;">🤝</div>
                            <h1 style="color:white; margin:8px 0; font-size:1.5rem;">Meeting Assistant</h1>
                        </div>
                        <div style="padding:32px;">
                            <h2 style="color:#333; margin-bottom:8px;">📝 Meeting Summary</h2>
                            <p style="color:#666;">Hi <strong>{toName}</strong>,</p>
                            <p style="color:#666;">Here is the AI-generated summary for <strong>{meetingTitle}</strong>:</p>

                            <div style="background:#f8f9fa; border-radius:12px; padding:20px; margin:20px 0;">
                                <h3 style="color:#333; margin-bottom:12px;">Summary</h3>
                                <p style="color:#555; line-height:1.7;">{summary}</p>
                            </div>

                            <div style="background:#f0f8ff; border-radius:12px; padding:20px; margin:20px 0; border-left:4px solid #0d6efd;">
                                <h3 style="color:#333; margin-bottom:12px;">Key Decisions</h3>
                                <p style="color:#555; line-height:1.7; white-space:pre-wrap;">{keyDecisions}</p>
                            </div>

                            <div style="text-align:center; margin-top:24px;">
                                <a href="http://localhost:5108/Meeting"
                                   style="background:linear-gradient(135deg,#667eea,#764ba2); color:white;
                                          padding:12px 32px; border-radius:10px; text-decoration:none;
                                          font-weight:600; display:inline-block;">
                                    View Meeting
                                </a>
                            </div>
                        </div>
                        <div style="background:#f8f9fa; padding:16px; text-align:center; color:#aaa; font-size:0.85rem;">
                            Meeting Assistant — Intelligent Meeting Management
                        </div>
                    </div>
                </body>
                </html>
                """;

            await SendEmailAsync(toEmail, toName, subject, html);
        }
    }
}