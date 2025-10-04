using CharityMain.Data;
using CharityMain.Models.Entities;
using CharityMain.Services;
using ClosedXML.Excel;
using iText.IO.Font.Constants;
using iText.Kernel.Colors;
using iText.Kernel.Font;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace CharityMain.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly PdfReportService _pdfService;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            PdfReportService pdfService)
        {
            _context = context;
            _userManager = userManager;
            _pdfService = pdfService;
        }

        // ===== DASHBOARD =====
        public async Task<IActionResult> Index()
        {
            // User Statistics
            ViewBag.TotalUsers = await _userManager.Users.CountAsync();
            ViewBag.ActiveUsers = await _userManager.Users.CountAsync(u => u.IsActive);
            ViewBag.InactiveUsers = await _userManager.Users.CountAsync(u => !u.IsActive);

            // NGO Statistics
            ViewBag.TotalNGOs = await _context.NGOs.CountAsync();
            ViewBag.ApprovedNGOs = await _context.NGOs.CountAsync(n => n.IsApproved);
            ViewBag.PendingNGOs = await _context.NGOs.CountAsync(n => !n.IsApproved);

            // Opportunity Statistics
            ViewBag.TotalOpportunities = await _context.Opportunities.CountAsync();
            ViewBag.ActiveOpportunities = await _context.Opportunities.CountAsync(o => o.Status == OpportunityStatus.Active);

            // Application Statistics
            ViewBag.TotalApplications = await _context.Applications.CountAsync();
            ViewBag.PendingApplications = await _context.Applications.CountAsync(a => a.Status == ApplicationStatus.Pending);

            // Role-based counts
            var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
            var ngoUsers = await _userManager.GetUsersInRoleAsync("NGO");
            var volunteerUsers = await _userManager.GetUsersInRoleAsync("Volunteer");
            var donorUsers = await _userManager.GetUsersInRoleAsync("Donor");

            ViewBag.TotalAdmins = adminUsers.Count;
            ViewBag.TotalNGOUsers = ngoUsers.Count;
            ViewBag.TotalVolunteers = volunteerUsers.Count;
            ViewBag.TotalDonors = donorUsers.Count;

            // Recent Activity
            ViewBag.RecentUsers = await _userManager.Users
                .OrderByDescending(u => u.CreatedAt)
                .Take(5)
                .Select(u => new { u.FirstName, u.LastName, u.Email, u.CreatedAt })
                .ToListAsync();

            return View();
        }

        // ===== ANALYTICS =====
        public async Task<IActionResult> Analytics()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetChartData(string chartType)
        {
            try
            {
                switch (chartType?.ToLower())
                {
                    case "userregistrations":
                        return await GetUserRegistrationData();
                    case "ngoapprovals":
                        return await GetNGOApprovalData();
                    case "opportunities":
                        return await GetOpportunityData();
                    case "roledistribution":
                        return await GetRoleDistributionData();
                    default:
                        return Json(new { success = false, message = "Invalid chart type" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<IActionResult> GetUserRegistrationData()
        {
            var sixMonthsAgo = DateTime.UtcNow.AddMonths(-6);
            var users = await _userManager.Users
                .Where(u => u.CreatedAt >= sixMonthsAgo)
                .ToListAsync();

            // Group by year and month
            var monthlyData = users
                .GroupBy(u => new { u.CreatedAt.Year, u.CreatedAt.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new
                {
                    month = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM yyyy"),
                    count = g.Count()
                })
                .ToList();

            // Ensure we have data for all 6 months (even if zero)
            var allMonths = new List<object>();
            for (int i = 5; i >= 0; i--)
            {
                var date = DateTime.UtcNow.AddMonths(-i);
                var monthStr = date.ToString("MMM yyyy");
                var existing = monthlyData.FirstOrDefault(m => m.month == monthStr);
                allMonths.Add(new
                {
                    month = monthStr,
                    count = existing?.count ?? 0
                });
            }

            return Json(new { success = true, data = allMonths });
        }

        private async Task<IActionResult> GetNGOApprovalData()
        {
            var approved = await _context.NGOs.CountAsync(n => n.IsApproved);
            var pending = await _context.NGOs.CountAsync(n => !n.IsApproved);

            return Json(new
            {
                success = true,
                data = new
                {
                    labels = new[] { "Approved", "Pending" },
                    values = new[] { approved, pending }
                }
            });
        }

        private async Task<IActionResult> GetOpportunityData()
        {
            var threeMonthsAgo = DateTime.UtcNow.AddMonths(-3);
            var opportunities = await _context.Opportunities
                .Where(o => o.CreatedAt >= threeMonthsAgo)
                .ToListAsync();

            // Group by year and month
            var monthlyData = opportunities
                .GroupBy(o => new { o.CreatedAt.Year, o.CreatedAt.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new
                {
                    month = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM yyyy"),
                    count = g.Count()
                })
                .ToList();

            // Ensure we have data for all 3 months (even if zero)
            var allMonths = new List<object>();
            for (int i = 2; i >= 0; i--)
            {
                var date = DateTime.UtcNow.AddMonths(-i);
                var monthStr = date.ToString("MMM yyyy");
                var existing = monthlyData.FirstOrDefault(m => m.month == monthStr);
                allMonths.Add(new
                {
                    month = monthStr,
                    count = existing?.count ?? 0
                });
            }

            return Json(new { success = true, data = allMonths });
        }

        private async Task<IActionResult> GetRoleDistributionData()
        {
            var adminCount = (await _userManager.GetUsersInRoleAsync("Admin")).Count;
            var ngoCount = (await _userManager.GetUsersInRoleAsync("NGO")).Count;
            var volunteerCount = (await _userManager.GetUsersInRoleAsync("Volunteer")).Count;
            var donorCount = (await _userManager.GetUsersInRoleAsync("Donor")).Count;

            return Json(new
            {
                success = true,
                data = new
                {
                    labels = new[] { "Admins", "NGOs", "Volunteers", "Donors" },
                    values = new[] { adminCount, ngoCount, volunteerCount, donorCount }
                }
            });
        }

        // ===== USER MANAGEMENT =====
        public async Task<IActionResult> Users()
        {
            var usersWithRoles = await _context.UserRolesSummary.ToListAsync();
            return View(usersWithRoles);
        }

        [HttpGet]
        public async Task<IActionResult> GetUserDetails(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Json(new { success = false, message = "User not found" });
            }

            var roles = await _userManager.GetRolesAsync(user);
            object additionalInfo = null;

            if (roles.Contains("NGO"))
            {
                var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == userId);
                if (ngo != null)
                {
                    additionalInfo = new
                    {
                        OrganizationName = ngo.OrganizationName,
                        Description = ngo.Description,
                        Mission = ngo.Mission ?? "Not provided",
                        City = ngo.City ?? "Not provided",
                        Country = ngo.Country ?? "Not provided",
                        IsApproved = ngo.IsApproved,
                        Website = ngo.Website ?? "Not provided",
                        CreatedAt = ngo.CreatedAt.ToString("MMM dd, yyyy")
                    };
                }
            }

            var userDetails = new
            {
                success = true,
                user = new
                {
                    Id = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    PhoneNumber = user.PhoneNumber ?? "Not provided",
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt.ToString("MMM dd, yyyy hh:mm tt"),
                    Role = roles.FirstOrDefault() ?? "No Role",
                    AdditionalInfo = additionalInfo
                }
            };

            return Json(userDetails);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleUserStatus(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null)
            {
                user.IsActive = !user.IsActive;
                await _userManager.UpdateAsync(user);
                return Json(new { success = true, isActive = user.IsActive, message = $"User {(user.IsActive ? "activated" : "deactivated")} successfully." });
            }
            return Json(new { success = false, message = "User not found." });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null)
            {
                // Delete related NGO data if user is an NGO
                var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == userId);
                if (ngo != null)
                {
                    _context.NGOs.Remove(ngo);
                    await _context.SaveChangesAsync();
                }

                // Delete from summary table
                var summary = await _context.UserRolesSummary.FirstOrDefaultAsync(s => s.UserId == userId);
                if (summary != null)
                {
                    _context.UserRolesSummary.Remove(summary);
                    await _context.SaveChangesAsync();
                }

                await _userManager.DeleteAsync(user);
                return Json(new { success = true, message = "User deleted successfully." });
            }

            return Json(new { success = false, message = "User not found." });
        }

        // ===== NGO MANAGEMENT =====
        public async Task<IActionResult> NGOs()
        {
            var ngos = await _context.NGOs
                .Include(n => n.User)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            return View(ngos);
        }

        [HttpGet]
        public async Task<IActionResult> GetNGODetails(int ngoId)
        {
            try
            {
                var ngo = await _context.NGOs
                    .Include(n => n.User)
                    .FirstOrDefaultAsync(n => n.Id == ngoId);

                if (ngo == null)
                {
                    return Json(new { success = false, message = "NGO not found" });
                }

                var ngoDetails = new
                {
                    success = true,
                    ngo = new
                    {
                        Id = ngo.Id,
                        OrganizationName = ngo.OrganizationName,
                        Description = ngo.Description,
                        Mission = ngo.Mission ?? "Not provided",
                        Website = ngo.Website ?? "Not provided",
                        Address = ngo.Address ?? "Not provided",
                        City = ngo.City ?? "Not provided",
                        Country = ngo.Country ?? "Not provided",
                        PostalCode = ngo.PostalCode ?? "Not provided",
                        IsApproved = ngo.IsApproved,
                        CreatedAt = ngo.CreatedAt.ToString("MMM dd, yyyy hh:mm tt"),
                        UserInfo = new
                        {
                            Name = $"{ngo.User.FirstName} {ngo.User.LastName}",
                            Email = ngo.User.Email,
                            Phone = ngo.User.PhoneNumber ?? "Not provided"
                        }
                    }
                };

                return Json(ngoDetails);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error loading NGO details: " + ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ApproveNGO(int ngoId)
        {
            var ngo = await _context.NGOs.FindAsync(ngoId);
            if (ngo != null)
            {
                ngo.IsApproved = true;
                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "NGO approved successfully." });
            }
            return Json(new { success = false, message = "NGO not found." });
        }

        [HttpPost]
        public async Task<IActionResult> RejectNGO(int ngoId)
        {
            var ngo = await _context.NGOs.FindAsync(ngoId);
            if (ngo != null)
            {
                ngo.IsApproved = false;
                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "NGO rejected." });
            }
            return Json(new { success = false, message = "NGO not found." });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteNGO(int ngoId)
        {
            var ngo = await _context.NGOs.Include(n => n.User).FirstOrDefaultAsync(n => n.Id == ngoId);
            if (ngo != null)
            {
                _context.NGOs.Remove(ngo);
                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "NGO deleted successfully." });
            }
            return Json(new { success = false, message = "NGO not found." });
        }

        // ===== OPPORTUNITIES MANAGEMENT =====
        public async Task<IActionResult> Opportunities()
        {
            var opportunities = await _context.Opportunities
                .Include(o => o.NGO)
                .ThenInclude(n => n.User)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return View(opportunities);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteOpportunity(int opportunityId)
        {
            var opportunity = await _context.Opportunities.FindAsync(opportunityId);
            if (opportunity != null)
            {
                _context.Opportunities.Remove(opportunity);
                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Opportunity deleted successfully." });
            }
            return Json(new { success = false, message = "Opportunity not found." });
        }

        // ===== APPLICATIONS MANAGEMENT =====
        public async Task<IActionResult> Applications()
        {
            var applications = await _context.Applications
                .Include(a => a.Opportunity)
                .ThenInclude(o => o.NGO)
                .Include(a => a.Volunteer)
                .OrderByDescending(a => a.ApplicationDate)
                .ToListAsync();

            return View(applications);
        }

        // ===== REPORTS & EXPORT =====
        public IActionResult Reports()
        {
            return View();
        }

        // EXCEL EXPORTS
        [HttpGet]
        public async Task<IActionResult> ExportUsersToExcel()
        {
            var users = await _userManager.Users.ToListAsync();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Users");

                // Headers
                worksheet.Cell(1, 1).Value = "First Name";
                worksheet.Cell(1, 2).Value = "Last Name";
                worksheet.Cell(1, 3).Value = "Email";
                worksheet.Cell(1, 4).Value = "Phone";
                worksheet.Cell(1, 5).Value = "Created At";
                worksheet.Cell(1, 6).Value = "Active";

                // Style headers
                var headerRange = worksheet.Range(1, 1, 1, 6);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;

                // Data
                int row = 2;
                foreach (var user in users)
                {
                    worksheet.Cell(row, 1).Value = user.FirstName;
                    worksheet.Cell(row, 2).Value = user.LastName;
                    worksheet.Cell(row, 3).Value = user.Email;
                    worksheet.Cell(row, 4).Value = user.PhoneNumber ?? "N/A";
                    worksheet.Cell(row, 5).Value = user.CreatedAt.ToString("yyyy-MM-dd");
                    worksheet.Cell(row, 6).Value = user.IsActive ? "Yes" : "No";
                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"Users_Report_{DateTime.Now:yyyyMMdd}.xlsx");
                }
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportNGOsToExcel()
        {
            var ngos = await _context.NGOs.Include(n => n.User).ToListAsync();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("NGOs");

                // Headers
                worksheet.Cell(1, 1).Value = "Organization Name";
                worksheet.Cell(1, 2).Value = "Contact Person";
                worksheet.Cell(1, 3).Value = "Email";
                worksheet.Cell(1, 4).Value = "City";
                worksheet.Cell(1, 5).Value = "Country";
                worksheet.Cell(1, 6).Value = "Approved";
                worksheet.Cell(1, 7).Value = "Created At";

                var headerRange = worksheet.Range(1, 1, 1, 7);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.LightGreen;

                int row = 2;
                foreach (var ngo in ngos)
                {
                    worksheet.Cell(row, 1).Value = ngo.OrganizationName;
                    worksheet.Cell(row, 2).Value = $"{ngo.User.FirstName} {ngo.User.LastName}";
                    worksheet.Cell(row, 3).Value = ngo.User.Email;
                    worksheet.Cell(row, 4).Value = ngo.City ?? "N/A";
                    worksheet.Cell(row, 5).Value = ngo.Country ?? "N/A";
                    worksheet.Cell(row, 6).Value = ngo.IsApproved ? "Yes" : "No";
                    worksheet.Cell(row, 7).Value = ngo.CreatedAt.ToString("yyyy-MM-dd");
                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"NGOs_Report_{DateTime.Now:yyyyMMdd}.xlsx");
                }
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportOpportunitiesToExcel()
        {
            var opportunities = await _context.Opportunities
                .Include(o => o.NGO)
                .ToListAsync();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Opportunities");

                // Headers
                worksheet.Cell(1, 1).Value = "Title";
                worksheet.Cell(1, 2).Value = "NGO Name";
                worksheet.Cell(1, 3).Value = "Location";
                worksheet.Cell(1, 4).Value = "Start Date";
                worksheet.Cell(1, 5).Value = "End Date";
                worksheet.Cell(1, 6).Value = "Status";
                worksheet.Cell(1, 7).Value = "Created At";

                var headerRange = worksheet.Range(1, 1, 1, 7);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.LightYellow;

                int row = 2;
                foreach (var opp in opportunities)
                {
                    worksheet.Cell(row, 1).Value = opp.Title;
                    worksheet.Cell(row, 2).Value = opp.NGO.OrganizationName;
                    worksheet.Cell(row, 3).Value = opp.Location ?? "N/A";
                    worksheet.Cell(row, 4).Value = opp.StartDate.ToString("yyyy-MM-dd");
                    worksheet.Cell(row, 5).Value = opp.EndDate.ToString("yyyy-MM-dd");
                    worksheet.Cell(row, 6).Value = opp.Status.ToString();
                    worksheet.Cell(row, 7).Value = opp.CreatedAt.ToString("yyyy-MM-dd");
                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"Opportunities_Report_{DateTime.Now:yyyyMMdd}.xlsx");
                }
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportApplicationsToExcel()
        {
            var applications = await _context.Applications
                .Include(a => a.Volunteer)
                .Include(a => a.Opportunity)
                .ThenInclude(o => o.NGO)
                .ToListAsync();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Applications");

                // Headers
                worksheet.Cell(1, 1).Value = "Volunteer Name";
                worksheet.Cell(1, 2).Value = "Opportunity";
                worksheet.Cell(1, 3).Value = "NGO";
                worksheet.Cell(1, 4).Value = "Application Date";
                worksheet.Cell(1, 5).Value = "Status";

                var headerRange = worksheet.Range(1, 1, 1, 5);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.LightCyan;

                int row = 2;
                foreach (var app in applications)
                {
                    worksheet.Cell(row, 1).Value = $"{app.Volunteer.FirstName} {app.Volunteer.LastName}";
                    worksheet.Cell(row, 2).Value = app.Opportunity.Title;
                    worksheet.Cell(row, 3).Value = app.Opportunity.NGO.OrganizationName;
                    worksheet.Cell(row, 4).Value = app.ApplicationDate.ToString("yyyy-MM-dd");
                    worksheet.Cell(row, 5).Value = app.Status.ToString();
                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"Applications_Report_{DateTime.Now:yyyyMMdd}.xlsx");
                }
            }
        }

        // PDF EXPORTS
        [HttpGet]
        public async Task<IActionResult> ExportSystemReportToPDF()
        {
            var totalUsers = await _userManager.Users.CountAsync();
            var totalNGOs = await _context.NGOs.CountAsync();
            var totalOpportunities = await _context.Opportunities.CountAsync();
            var totalApplications = await _context.Applications.CountAsync();
            var totalVolunteerHours = await _context.VolunteerHours
                .Where(vh => vh.IsVerified)
                .SumAsync(vh => (decimal?)vh.HoursLogged) ?? 0;

            var recentUsers = await _userManager.Users
                .OrderByDescending(u => u.CreatedAt)
                .Take(10)
                .ToListAsync();

            var recentNGOs = await _context.NGOs
                .OrderByDescending(n => n.CreatedAt)
                .Take(10)
                .ToListAsync();

            var pdfBytes = _pdfService.GenerateAdminSystemReport(
                totalUsers,
                totalNGOs,
                totalOpportunities,
                totalApplications,
                totalVolunteerHours,
                recentUsers,
                recentNGOs
            );

            return File(pdfBytes, "application/pdf", $"System_Report_{DateTime.Now:yyyyMMdd}.pdf");
        }

        [HttpGet]
        public async Task<IActionResult> ExportUsersToPDF()
        {
            var users = await _userManager.Users
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            using (var memoryStream = new MemoryStream())
            {
                var writer = new PdfWriter(memoryStream);
                var pdf = new PdfDocument(writer);
                var document = new Document(pdf);

                // Create bold font
                var boldFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
                var normalFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

                // Title
                document.Add(new Paragraph("Users Report")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(boldFont)
                    .SetFontSize(20)
                    .SetMarginBottom(20));

                document.Add(new Paragraph($"Generated: {DateTime.Now:MMMM dd, yyyy}")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(normalFont)
                    .SetFontSize(12)
                    .SetMarginBottom(30));

                // Create table
                var table = new Table(6);
                table.SetWidth(UnitValue.CreatePercentValue(100));

                // Headers
                table.AddHeaderCell(new Cell().Add(new Paragraph("First Name").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                table.AddHeaderCell(new Cell().Add(new Paragraph("Last Name").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                table.AddHeaderCell(new Cell().Add(new Paragraph("Email").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                table.AddHeaderCell(new Cell().Add(new Paragraph("Phone").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                table.AddHeaderCell(new Cell().Add(new Paragraph("Created").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                table.AddHeaderCell(new Cell().Add(new Paragraph("Status").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));

                // Data
                foreach (var user in users)
                {
                    table.AddCell(user.FirstName ?? "N/A");
                    table.AddCell(user.LastName ?? "N/A");
                    table.AddCell(user.Email ?? "N/A");
                    table.AddCell(user.PhoneNumber ?? "N/A");
                    table.AddCell(user.CreatedAt.ToString("MMM dd, yyyy"));
                    table.AddCell(user.IsActive ? "Active" : "Inactive");
                }

                document.Add(table);
                document.Close();

                return File(memoryStream.ToArray(), "application/pdf", $"Users_Report_{DateTime.Now:yyyyMMdd}.pdf");
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportNGOsToPDF()
        {
            var ngos = await _context.NGOs
                .Include(n => n.User)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            using (var memoryStream = new MemoryStream())
            {
                var writer = new PdfWriter(memoryStream);
                var pdf = new PdfDocument(writer);
                var document = new Document(pdf);

                // Create bold font
                var boldFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
                var normalFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

                // Title
                document.Add(new Paragraph("NGOs Report")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(boldFont)
                    .SetFontSize(20)
                    .SetMarginBottom(20));

                document.Add(new Paragraph($"Generated: {DateTime.Now:MMMM dd, yyyy}")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(normalFont)
                    .SetFontSize(12)
                    .SetMarginBottom(30));

                // Create table
                var table = new Table(5);
                table.SetWidth(UnitValue.CreatePercentValue(100));

                // Headers
                table.AddHeaderCell(new Cell().Add(new Paragraph("Organization").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                table.AddHeaderCell(new Cell().Add(new Paragraph("Contact").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                table.AddHeaderCell(new Cell().Add(new Paragraph("City").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                table.AddHeaderCell(new Cell().Add(new Paragraph("Status").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                table.AddHeaderCell(new Cell().Add(new Paragraph("Created").SetFont(boldFont)).SetBackgroundColor(ColorConstants.LIGHT_GRAY));

                // Data
                foreach (var ngo in ngos)
                {
                    table.AddCell(ngo.OrganizationName ?? "N/A");
                    table.AddCell($"{ngo.User.FirstName} {ngo.User.LastName}");
                    table.AddCell(ngo.City ?? "N/A");
                    table.AddCell(ngo.IsApproved ? "Approved" : "Pending");
                    table.AddCell(ngo.CreatedAt.ToString("MMM dd, yyyy"));
                }

                document.Add(table);
                document.Close();

                return File(memoryStream.ToArray(), "application/pdf", $"NGOs_Report_{DateTime.Now:yyyyMMdd}.pdf");
            }
        }

        // ===== ADMIN ROLE MANAGEMENT =====
        [HttpPost]
        public async Task<IActionResult> MakeAdmin(string email)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email))
                {
                    return Json(new { success = false, message = "Email is required." });
                }

                var user = await _userManager.FindByEmailAsync(email.Trim());
                if (user == null)
                {
                    return Json(new { success = false, message = "User not found with this email." });
                }

                // Check if user is already an admin
                var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
                if (isAdmin)
                {
                    return Json(new { success = false, message = "This user is already an administrator." });
                }

                // Get current roles
                var currentRoles = await _userManager.GetRolesAsync(user);

                // Add Admin role
                var result = await _userManager.AddToRoleAsync(user, "Admin");

                if (result.Succeeded)
                {
                    // Update UserRolesSummary table
                    var summaryEntry = await _context.UserRolesSummary
                        .FirstOrDefaultAsync(u => u.UserId == user.Id);

                    if (summaryEntry != null)
                    {
                        summaryEntry.RoleName = "Admin";
                        await _context.SaveChangesAsync();
                    }
                    else
                    {
                        // Add new entry if doesn't exist
                        _context.UserRolesSummary.Add(new UserRolesSummary
                        {
                            UserId = user.Id,
                            UserEmail = user.Email,
                            UserName = $"{user.FirstName} {user.LastName}",
                            RoleName = "Admin",
                            CreatedAt = DateTime.UtcNow
                        });
                        await _context.SaveChangesAsync();
                    }

                    return Json(new
                    {
                        success = true,
                        message = $"{user.FirstName} {user.LastName} has been granted administrator access.",
                        userName = $"{user.FirstName} {user.LastName}",
                        userEmail = user.Email
                    });
                }

                return Json(new { success = false, message = "Failed to grant admin access." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> RemoveAdmin(string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                {
                    return Json(new { success = false, message = "User ID is required." });
                }

                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return Json(new { success = false, message = "User not found." });
                }

                // Prevent removing the current admin (yourself)
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser.Id == userId)
                {
                    return Json(new { success = false, message = "You cannot remove your own admin access." });
                }

                // Check if user is an admin
                var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
                if (!isAdmin)
                {
                    return Json(new { success = false, message = "This user is not an administrator." });
                }

                // Remove Admin role
                var result = await _userManager.RemoveFromRoleAsync(user, "Admin");

                if (result.Succeeded)
                {
                    // Assign default "Volunteer" role
                    await _userManager.AddToRoleAsync(user, "Volunteer");

                    // Update UserRolesSummary table
                    var summaryEntry = await _context.UserRolesSummary
                        .FirstOrDefaultAsync(u => u.UserId == user.Id);

                    if (summaryEntry != null)
                    {
                        summaryEntry.RoleName = "Volunteer";
                        await _context.SaveChangesAsync();
                    }

                    return Json(new
                    {
                        success = true,
                        message = $"{user.FirstName} {user.LastName}'s administrator access has been revoked.",
                        userName = $"{user.FirstName} {user.LastName}"
                    });
                }

                return Json(new { success = false, message = "Failed to remove admin access." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        // ===== SETTINGS =====
        // ===== SETTINGS =====
        public async Task<IActionResult> Settings()
        {
            // Try to get existing settings
            var settings = await _context.SystemSettings.FirstOrDefaultAsync();

            // If no settings exist, create default ones
            if (settings == null)
            {
                settings = new SystemSettings();
                _context.SystemSettings.Add(settings);
                await _context.SaveChangesAsync();
            }

            return View(settings);
        }

        [HttpPost]
        public async Task<IActionResult> Settings(SystemSettings model)
        {
            if (ModelState.IsValid)
            {
                var settings = await _context.SystemSettings.FirstOrDefaultAsync();

                if (settings == null)
                {
                    _context.SystemSettings.Add(model);
                }
                else
                {
                    settings.SystemName = model.SystemName;
                    settings.AdminEmail = model.AdminEmail;
                    settings.SupportEmail = model.SupportEmail;
                    settings.TimeZone = model.TimeZone;
                    settings.SmtpServer = model.SmtpServer;
                    settings.SmtpPort = model.SmtpPort;
                    settings.SmtpUsername = model.SmtpUsername;
                    settings.SmtpPassword = model.SmtpPassword;
                    settings.EnableSSL = model.EnableSSL;
                    settings.EnableEmailNotifications = model.EnableEmailNotifications;
                    settings.NGOApprovalNotifications = model.NGOApprovalNotifications;
                    settings.NewUserRegistrationNotifications = model.NewUserRegistrationNotifications;
                    settings.NewOpportunityNotifications = model.NewOpportunityNotifications;
                    settings.SystemAlerts = model.SystemAlerts;
                    settings.MinimumPasswordLength = model.MinimumPasswordLength;
                    settings.RequireDigitInPassword = model.RequireDigitInPassword;
                    settings.RequireUppercaseLetter = model.RequireUppercaseLetter;
                    settings.RequireSpecialCharacter = model.RequireSpecialCharacter;
                    settings.SessionTimeout = model.SessionTimeout;
                    settings.MaintenanceMode = model.MaintenanceMode;
                    settings.LastUpdated = DateTime.Now;

                    _context.SystemSettings.Update(settings);
                }

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Settings updated successfully!";
                return RedirectToAction(nameof(Settings));
            }

            return View(model);
        }
    }
}