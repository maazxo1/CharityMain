// CREATE THIS FILE: Services/PdfReportService.cs
// COMPLETELY FIXED - NO .SetBold() ERRORS

using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using iText.Kernel.Colors;
using iText.Kernel.Font;
using iText.IO.Font.Constants;
using CharityMain.Models.Entities;

namespace CharityMain.Services
{
    public class PdfReportService
    {
        // Helper method to create fonts
        private PdfFont GetBoldFont()
        {
            return PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
        }

        private PdfFont GetNormalFont()
        {
            return PdfFontFactory.CreateFont(StandardFonts.HELVETICA);
        }

        public byte[] GenerateNGOReport(
            string ngoName,
            int totalOpportunities,
            int activeOpportunities,
            int totalApplications,
            int approvedApplications,
            decimal totalHours,
            int uniqueVolunteers,
            List<Opportunity> opportunities,
            List<Application> applications)
        {
            using (var memoryStream = new MemoryStream())
            {
                PdfWriter writer = new PdfWriter(memoryStream);
                PdfDocument pdf = new PdfDocument(writer);
                Document document = new Document(pdf);

                var boldFont = GetBoldFont();
                var normalFont = GetNormalFont();

                // Title
                var title = new Paragraph("NGO Performance Report")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(boldFont)
                    .SetFontSize(24)
                    .SetMarginBottom(20);
                document.Add(title);

                // NGO Info
                var ngoInfo = new Paragraph($"Organization: {ngoName}")
                    .SetFont(boldFont)
                    .SetFontSize(14);
                document.Add(ngoInfo);

                var reportDate = new Paragraph($"Report Generated: {DateTime.Now:MMMM dd, yyyy}")
                    .SetFont(normalFont)
                    .SetFontSize(12)
                    .SetMarginBottom(20);
                document.Add(reportDate);

                // Summary Statistics
                var summaryTitle = new Paragraph("Summary Statistics")
                    .SetFont(boldFont)
                    .SetFontSize(16)
                    .SetMarginTop(20);
                document.Add(summaryTitle);

                var summaryTable = new Table(2);
                summaryTable.SetWidth(UnitValue.CreatePercentValue(100));

                // Headers
                summaryTable.AddHeaderCell(new Cell()
                    .Add(new Paragraph("Metric").SetFont(boldFont))
                    .SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                summaryTable.AddHeaderCell(new Cell()
                    .Add(new Paragraph("Value").SetFont(boldFont))
                    .SetBackgroundColor(ColorConstants.LIGHT_GRAY));

                // Data
                summaryTable.AddCell("Total Opportunities");
                summaryTable.AddCell(totalOpportunities.ToString());
                summaryTable.AddCell("Active Opportunities");
                summaryTable.AddCell(activeOpportunities.ToString());
                summaryTable.AddCell("Total Applications");
                summaryTable.AddCell(totalApplications.ToString());
                summaryTable.AddCell("Approved Applications");
                summaryTable.AddCell(approvedApplications.ToString());
                summaryTable.AddCell("Total Volunteer Hours");
                summaryTable.AddCell(totalHours.ToString("N1"));
                summaryTable.AddCell("Unique Volunteers");
                summaryTable.AddCell(uniqueVolunteers.ToString());

                document.Add(summaryTable);

                // Opportunities Section
                if (opportunities.Any())
                {
                    document.Add(new AreaBreak());

                    var oppsTitle = new Paragraph("Recent Opportunities")
                        .SetFont(boldFont)
                        .SetFontSize(16)
                        .SetMarginTop(20);
                    document.Add(oppsTitle);

                    var oppsTable = new Table(5);
                    oppsTable.SetWidth(UnitValue.CreatePercentValue(100));

                    oppsTable.AddHeaderCell(new Cell().Add(new Paragraph("Title").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                    oppsTable.AddHeaderCell(new Cell().Add(new Paragraph("Location").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                    oppsTable.AddHeaderCell(new Cell().Add(new Paragraph("Start Date").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                    oppsTable.AddHeaderCell(new Cell().Add(new Paragraph("End Date").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                    oppsTable.AddHeaderCell(new Cell().Add(new Paragraph("Status").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));

                    foreach (var opp in opportunities.Take(10))
                    {
                        oppsTable.AddCell(opp.Title ?? "N/A");
                        oppsTable.AddCell(opp.Location ?? "N/A");
                        oppsTable.AddCell(opp.StartDate.ToString("MMM dd, yyyy"));
                        oppsTable.AddCell(opp.EndDate.ToString("MMM dd, yyyy"));
                        oppsTable.AddCell(opp.Status.ToString());
                    }

                    document.Add(oppsTable);
                }

                // Applications Section
                if (applications.Any())
                {
                    document.Add(new AreaBreak());

                    var appsTitle = new Paragraph("Recent Applications")
                        .SetFont(boldFont)
                        .SetFontSize(16)
                        .SetMarginTop(20);
                    document.Add(appsTitle);

                    var appsTable = new Table(4);
                    appsTable.SetWidth(UnitValue.CreatePercentValue(100));

                    appsTable.AddHeaderCell(new Cell().Add(new Paragraph("Volunteer").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                    appsTable.AddHeaderCell(new Cell().Add(new Paragraph("Opportunity").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                    appsTable.AddHeaderCell(new Cell().Add(new Paragraph("Date").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                    appsTable.AddHeaderCell(new Cell().Add(new Paragraph("Status").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));

                    foreach (var app in applications.Take(15))
                    {
                        appsTable.AddCell($"{app.Volunteer.FirstName} {app.Volunteer.LastName}");
                        appsTable.AddCell(app.Opportunity.Title ?? "N/A");
                        appsTable.AddCell(app.ApplicationDate.ToString("MMM dd, yyyy"));
                        appsTable.AddCell(app.Status.ToString());
                    }

                    document.Add(appsTable);
                }

                // Footer
                var footer = new Paragraph($"Generated by NGO Volunteer Management System | {DateTime.Now:yyyy}")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(normalFont)
                    .SetFontSize(10)
                    .SetMarginTop(30);
                document.Add(footer);

                document.Close();
                return memoryStream.ToArray();
            }
        }

        public byte[] GenerateVolunteerCertificate(
            string volunteerName,
            string ngoName,
            string opportunityTitle,
            decimal hoursCompleted,
            DateTime completionDate)
        {
            using (var memoryStream = new MemoryStream())
            {
                PdfWriter writer = new PdfWriter(memoryStream);
                PdfDocument pdf = new PdfDocument(writer);
                Document document = new Document(pdf);

                var boldFont = GetBoldFont();
                var normalFont = GetNormalFont();

                document.SetMargins(40, 40, 40, 40);

                // Title
                var title = new Paragraph("CERTIFICATE OF APPRECIATION")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(boldFont)
                    .SetFontSize(28)
                    .SetMarginTop(50)
                    .SetMarginBottom(30);
                document.Add(title);

                // Subtitle
                var subtitle = new Paragraph("This is to certify that")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(normalFont)
                    .SetFontSize(14)
                    .SetMarginBottom(20);
                document.Add(subtitle);

                // Volunteer Name
                var volunteerNamePara = new Paragraph(volunteerName)
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(boldFont)
                    .SetFontSize(24)
                    .SetUnderline()
                    .SetMarginBottom(30);
                document.Add(volunteerNamePara);

                // Achievement
                var achievement = new Paragraph(
                    $"has successfully completed {hoursCompleted} volunteer hours\n" +
                    $"for the opportunity: {opportunityTitle}\n" +
                    $"in partnership with {ngoName}")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(normalFont)
                    .SetFontSize(14)
                    .SetMarginBottom(40);
                document.Add(achievement);

                // Date
                var datePara = new Paragraph($"Completed on: {completionDate:MMMM dd, yyyy}")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(normalFont)
                    .SetFontSize(12)
                    .SetMarginBottom(50);
                document.Add(datePara);

                // Signatures
                var signatureTable = new Table(2);
                signatureTable.SetWidth(UnitValue.CreatePercentValue(80));
                signatureTable.SetHorizontalAlignment(HorizontalAlignment.CENTER);

                var signatureCell1 = new Cell()
                    .Add(new Paragraph("_______________________\nNGO Representative"))
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER);

                var signatureCell2 = new Cell()
                    .Add(new Paragraph("_______________________\nDate"))
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER);

                signatureTable.AddCell(signatureCell1);
                signatureTable.AddCell(signatureCell2);
                document.Add(signatureTable);

                // Footer
                var footer = new Paragraph("Thank you for your dedication and service!")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(normalFont)
                    .SetFontSize(10)
                    .SetMarginTop(40);
                document.Add(footer);

                document.Close();
                return memoryStream.ToArray();
            }
        }

        public byte[] GenerateAdminSystemReport(
            int totalUsers,
            int totalNGOs,
            int totalOpportunities,
            int totalApplications,
            decimal totalVolunteerHours,
            List<ApplicationUser> recentUsers,
            List<NGO> recentNGOs)
        {
            using (var memoryStream = new MemoryStream())
            {
                PdfWriter writer = new PdfWriter(memoryStream);
                PdfDocument pdf = new PdfDocument(writer);
                Document document = new Document(pdf);

                var boldFont = GetBoldFont();
                var normalFont = GetNormalFont();

                // Title
                var title = new Paragraph("System Administration Report")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(boldFont)
                    .SetFontSize(24)
                    .SetMarginBottom(20);
                document.Add(title);

                var reportDate = new Paragraph($"Generated: {DateTime.Now:MMMM dd, yyyy HH:mm}")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(normalFont)
                    .SetFontSize(12)
                    .SetMarginBottom(30);
                document.Add(reportDate);

                // System Overview
                var overviewTitle = new Paragraph("System Overview")
                    .SetFont(boldFont)
                    .SetFontSize(18)
                    .SetMarginBottom(10);
                document.Add(overviewTitle);

                var overviewTable = new Table(2);
                overviewTable.SetWidth(UnitValue.CreatePercentValue(100));

                overviewTable.AddHeaderCell(new Cell()
                    .Add(new Paragraph("Metric").SetFont(boldFont))
                    .SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                overviewTable.AddHeaderCell(new Cell()
                    .Add(new Paragraph("Count").SetFont(boldFont))
                    .SetBackgroundColor(ColorConstants.LIGHT_GRAY));

                overviewTable.AddCell("Total Users");
                overviewTable.AddCell(totalUsers.ToString());
                overviewTable.AddCell("Total NGOs");
                overviewTable.AddCell(totalNGOs.ToString());
                overviewTable.AddCell("Total Opportunities");
                overviewTable.AddCell(totalOpportunities.ToString());
                overviewTable.AddCell("Total Applications");
                overviewTable.AddCell(totalApplications.ToString());
                overviewTable.AddCell("Total Volunteer Hours");
                overviewTable.AddCell(totalVolunteerHours.ToString("N1"));

                document.Add(overviewTable);

                // Recent Users
                if (recentUsers.Any())
                {
                    document.Add(new AreaBreak());

                    var usersTitle = new Paragraph("Recent User Registrations")
                        .SetFont(boldFont)
                        .SetFontSize(16)
                        .SetMarginTop(20)
                        .SetMarginBottom(10);
                    document.Add(usersTitle);

                    var usersTable = new Table(4);
                    usersTable.SetWidth(UnitValue.CreatePercentValue(100));

                    usersTable.AddHeaderCell(new Cell().Add(new Paragraph("Name").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                    usersTable.AddHeaderCell(new Cell().Add(new Paragraph("Email").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                    usersTable.AddHeaderCell(new Cell().Add(new Paragraph("Status").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                    usersTable.AddHeaderCell(new Cell().Add(new Paragraph("Created").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));

                    foreach (var user in recentUsers.Take(10))
                    {
                        usersTable.AddCell($"{user.FirstName} {user.LastName}");
                        usersTable.AddCell(user.Email ?? "N/A");
                        usersTable.AddCell(user.IsActive ? "Active" : "Inactive");
                        usersTable.AddCell(user.CreatedAt.ToString("MMM dd, yyyy"));
                    }

                    document.Add(usersTable);
                }

                // Recent NGOs
                if (recentNGOs.Any())
                {
                    var ngosTitle = new Paragraph("Recent NGO Registrations")
                        .SetFont(boldFont)
                        .SetFontSize(16)
                        .SetMarginTop(30)
                        .SetMarginBottom(10);
                    document.Add(ngosTitle);

                    var ngosTable = new Table(4);
                    ngosTable.SetWidth(UnitValue.CreatePercentValue(100));

                    ngosTable.AddHeaderCell(new Cell().Add(new Paragraph("Organization").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                    ngosTable.AddHeaderCell(new Cell().Add(new Paragraph("City").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                    ngosTable.AddHeaderCell(new Cell().Add(new Paragraph("Status").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                    ngosTable.AddHeaderCell(new Cell().Add(new Paragraph("Created").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));

                    foreach (var ngo in recentNGOs.Take(10))
                    {
                        ngosTable.AddCell(ngo.OrganizationName ?? "N/A");
                        ngosTable.AddCell(ngo.City ?? "N/A");
                        ngosTable.AddCell(ngo.IsApproved ? "Approved" : "Pending");
                        ngosTable.AddCell(ngo.CreatedAt.ToString("MMM dd, yyyy"));
                    }

                    document.Add(ngosTable);
                }

                // Footer
                var footer = new Paragraph("NGO Volunteer Management System - Admin Report")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(normalFont)
                    .SetFontSize(10)
                    .SetMarginTop(40);
                document.Add(footer);

                document.Close();
                return memoryStream.ToArray();
            }
        }
    }
}