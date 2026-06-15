using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using iText.Kernel.Colors;
using iText.Kernel.Font;
using iText.IO.Font.Constants;

namespace MeetingAssistant.Web.Services
{
    public class PdfExportService
    {
        public byte[] GenerateMeetingSummaryPdf(
            string meetingTitle,
            string meetingDate,
            string organizerName,
            string summaryText,
            string keyDecisions,
            List<string> actionItems)
        {
            using var memoryStream = new MemoryStream();
            var writer = new PdfWriter(memoryStream);
            var pdf = new PdfDocument(writer);
            var document = new Document(pdf);

            // Fonts
            var boldFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
            var regularFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

            // Colors
            var primaryColor = new DeviceRgb(102, 126, 234);
            var secondaryColor = new DeviceRgb(118, 75, 162);
            var darkColor = new DeviceRgb(51, 51, 51);
            var lightGray = new DeviceRgb(240, 242, 245);
            var white = new DeviceRgb(255, 255, 255);

            // Header
            var header = new Table(1).UseAllAvailableWidth();
            var headerCell = new Cell()
                .Add(new Paragraph("Meeting Assistant")
                    .SetFont(boldFont).SetFontSize(10).SetFontColor(new DeviceRgb(200, 200, 255)))
                .Add(new Paragraph("Meeting Summary Report")
                    .SetFont(boldFont).SetFontSize(22).SetFontColor(white))
                .Add(new Paragraph(meetingTitle)
                    .SetFont(regularFont).SetFontSize(14).SetFontColor(new DeviceRgb(220, 220, 255)))
                .SetBackgroundColor(primaryColor)
                .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                .SetPadding(20);
            header.AddCell(headerCell);
            document.Add(header);
            document.Add(new Paragraph("\n"));

            // Meeting Info Table
            var infoTable = new Table(new float[] { 1, 2 }).UseAllAvailableWidth();
            infoTable.SetMarginBottom(15);

            void AddInfoRow(string label, string value)
            {
                infoTable.AddCell(new Cell()
                    .Add(new Paragraph(label).SetFont(boldFont).SetFontSize(11).SetFontColor(darkColor))
                    .SetBackgroundColor(lightGray)
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                    .SetPadding(8));
                infoTable.AddCell(new Cell()
                    .Add(new Paragraph(value).SetFont(regularFont).SetFontSize(11).SetFontColor(darkColor))
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                    .SetPadding(8));
            }

            AddInfoRow("Meeting Title:", meetingTitle);
            AddInfoRow("Date:", meetingDate);
            AddInfoRow("Organizer:", organizerName);
            AddInfoRow("Generated:", DateTime.Now.ToString("MMMM dd, yyyy hh:mm tt"));
            AddInfoRow("AI Model:", "GPT-3.5 Turbo");
            document.Add(infoTable);

            // Section helper
            void AddSection(string title, DeviceRgb color)
            {
                var sectionTable = new Table(1).UseAllAvailableWidth();
                sectionTable.AddCell(new Cell()
                    .Add(new Paragraph(title).SetFont(boldFont).SetFontSize(13).SetFontColor(white))
                    .SetBackgroundColor(color)
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                    .SetPadding(10));
                document.Add(sectionTable);
            }

            // Summary Section
            AddSection("Meeting Summary", primaryColor);
            var summaryBox = new Table(1).UseAllAvailableWidth();
            summaryBox.AddCell(new Cell()
                .Add(new Paragraph(summaryText)
                    .SetFont(regularFont).SetFontSize(11).SetFontColor(darkColor))
                .SetBackgroundColor(lightGray)
                .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                .SetPadding(12));
            document.Add(summaryBox);
            document.Add(new Paragraph("\n"));

            // Key Decisions Section
            if (!string.IsNullOrEmpty(keyDecisions))
            {
                AddSection("Key Decisions", secondaryColor);
                var decisionsBox = new Table(1).UseAllAvailableWidth();
                decisionsBox.AddCell(new Cell()
                    .Add(new Paragraph(keyDecisions)
                        .SetFont(regularFont).SetFontSize(11).SetFontColor(darkColor))
                    .SetBackgroundColor(lightGray)
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                    .SetPadding(12));
                document.Add(decisionsBox);
                document.Add(new Paragraph("\n"));
            }

            // Action Items Section
            if (actionItems.Any())
            {
                AddSection("Action Items", new DeviceRgb(245, 87, 108));
                var actionTable = new Table(new float[] { 0.5f, 3, 1 }).UseAllAvailableWidth();

                // Header row
                actionTable.AddHeaderCell(new Cell()
                    .Add(new Paragraph("#").SetFont(boldFont).SetFontSize(11).SetFontColor(white))
                    .SetBackgroundColor(new DeviceRgb(245, 87, 108))
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER).SetPadding(8));
                actionTable.AddHeaderCell(new Cell()
                    .Add(new Paragraph("Task").SetFont(boldFont).SetFontSize(11).SetFontColor(white))
                    .SetBackgroundColor(new DeviceRgb(245, 87, 108))
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER).SetPadding(8));
                actionTable.AddHeaderCell(new Cell()
                    .Add(new Paragraph("Status").SetFont(boldFont).SetFontSize(11).SetFontColor(white))
                    .SetBackgroundColor(new DeviceRgb(245, 87, 108))
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER).SetPadding(8));

                for (int i = 0; i < actionItems.Count; i++)
                {
                    var bg = i % 2 == 0 ? white : lightGray;
                    actionTable.AddCell(new Cell()
                        .Add(new Paragraph($"{i + 1}").SetFont(regularFont).SetFontSize(11))
                        .SetBackgroundColor(bg)
                        .SetBorder(iText.Layout.Borders.Border.NO_BORDER).SetPadding(8));
                    actionTable.AddCell(new Cell()
                        .Add(new Paragraph(actionItems[i]).SetFont(regularFont).SetFontSize(11))
                        .SetBackgroundColor(bg)
                        .SetBorder(iText.Layout.Borders.Border.NO_BORDER).SetPadding(8));
                    actionTable.AddCell(new Cell()
                        .Add(new Paragraph("Pending").SetFont(regularFont).SetFontSize(11)
                            .SetFontColor(new DeviceRgb(245, 124, 0)))
                        .SetBackgroundColor(bg)
                        .SetBorder(iText.Layout.Borders.Border.NO_BORDER).SetPadding(8));
                }
                document.Add(actionTable);
                document.Add(new Paragraph("\n"));
            }

            // Footer
            var footerTable = new Table(1).UseAllAvailableWidth();
            footerTable.AddCell(new Cell()
                .Add(new Paragraph("Generated by Meeting Assistant — Intelligent Meeting Management Platform")
                    .SetFont(regularFont).SetFontSize(9)
                    .SetFontColor(new DeviceRgb(150, 150, 150))
                    .SetTextAlignment(TextAlignment.CENTER))
                .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                .SetPadding(10));
            document.Add(footerTable);

            document.Close();
            return memoryStream.ToArray();
        }
    }
}