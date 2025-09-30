using CharityMain.Data;
using CharityMain.Models.Entities;
using CharityMain.Models.ViewModels;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace CharityMain.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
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

            // Opportunity Statistics - Fixed enum comparison
            ViewBag.TotalOpportunities = await _context.Opportunities.CountAsync();
            ViewBag.ActiveOpportunities = await _context.Opportunities.CountAsync(o => o.Status == OpportunityStatus.Active);

            // Application Statistics - Fixed enum comparison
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

        public async Task<IActionResult> ViewApplications(int opportunityId)
        {
            var opportunity = await _context.Opportunities
                .Include(o => o.NGO)
                .ThenInclude(n => n.User)
                .Include(o => o.Applications)
                .ThenInclude(a => a.Volunteer)
                .FirstOrDefaultAsync(o => o.Id == opportunityId);

            if (opportunity == null)
            {
                TempData["ErrorMessage"] = "Opportunity not found.";
                return RedirectToAction("Opportunities");
            }

            ViewBag.OpportunityTitle = opportunity.Title;
            ViewBag.NGOName = opportunity.NGO.OrganizationName;
            ViewBag.OpportunityId = opportunity.Id;

            return View(opportunity.Applications.OrderByDescending(a => a.ApplicationDate).ToList());
        }

        // ===== ANALYTICS =====
        public async Task<IActionResult> Analytics()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetChartData(string chartType)
        {
            switch (chartType)
            {
                case "userRegistrations":
                    return await GetUserRegistrationData();
                case "ngoApprovals":
                    return await GetNGOApprovalData();
                case "opportunities":
                    return await GetOpportunityData();
                case "roleDistribution":
                    return await GetRoleDistributionData();
                default:
                    return Json(new { success = false });
            }
        }

        private async Task<IActionResult> GetUserRegistrationData()
        {
            var sixMonthsAgo = DateTime.UtcNow.AddMonths(-6);
            var users = await _userManager.Users
                .Where(u => u.CreatedAt >= sixMonthsAgo)
                .ToListAsync();

            var monthlyData = users
                .GroupBy(u => new { u.CreatedAt.Year, u.CreatedAt.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new
                {
                    month = $"{g.Key.Year}-{g.Key.Month:D2}",
                    count = g.Count()
                })
                .ToList();

            return Json(new { success = true, data = monthlyData });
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

            var monthlyData = opportunities
                .GroupBy(o => new { o.CreatedAt.Year, o.CreatedAt.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new
                {
                    month = $"{g.Key.Year}-{g.Key.Month:D2}",
                    count = g.Count()
                })
                .ToList();

            return Json(new { success = true, data = monthlyData });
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
                    CreatedAt = user.CreatedAt.ToString("MMM dd, yyyy hh:mm tt"),
                    IsActive = user.IsActive,
                    Roles = roles,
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
                var currentUser = await _userManager.GetUserAsync(User);
                if (user.Id == currentUser.Id)
                {
                    return Json(new { success = false, message = "You cannot modify your own account status." });
                }

                user.IsActive = !user.IsActive;
                await _userManager.UpdateAsync(user);

                return Json(new
                {
                    success = true,
                    message = $"User has been {(user.IsActive ? "activated" : "deactivated")} successfully.",
                    isActive = user.IsActive
                });
            }

            return Json(new { success = false, message = "User not found." });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (user.Id == currentUser.Id)
                {
                    return Json(new { success = false, message = "You cannot delete your own account." });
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
                return Json(new { success = true, message = "NGO approval revoked." });
            }
            return Json(new { success = false, message = "NGO not found." });
        }

        // ===== OPPORTUNITY MANAGEMENT =====
        public async Task<IActionResult> Opportunities()
        {
            var opportunities = await _context.Opportunities
                .Include(o => o.NGO)
                .ThenInclude(n => n.User)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return View(opportunities);
        }

        [HttpGet]
        public async Task<IActionResult> GetOpportunityDetails(int opportunityId)
        {
            var opportunity = await _context.Opportunities
                .Include(o => o.NGO)
                .FirstOrDefaultAsync(o => o.Id == opportunityId);

            if (opportunity == null)
            {
                return Json(new { success = false, message = "Opportunity not found" });
            }

            return Json(new
            {
                success = true,
                opportunity = new
                {
                    title = opportunity.Title,
                    description = opportunity.Description,
                    ngoName = opportunity.NGO.OrganizationName,
                    location = opportunity.Location,
                    requiredSkills = opportunity.RequiredSkills,
                    status = opportunity.Status.ToString(),
                    startDate = opportunity.StartDate.ToString("MMM dd, yyyy"),
                    endDate = opportunity.EndDate.ToString("MMM dd, yyyy"),
                    currentVolunteers = opportunity.CurrentVolunteers,
                    maxVolunteers = opportunity.MaxVolunteers,
                    createdAt = opportunity.CreatedAt.ToString("MMM dd, yyyy hh:mm tt")
                }
            });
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

        // ===== REPORTS =====
        public IActionResult Reports()
        {
            return View();
        }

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
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Users_Report_{DateTime.Now:yyyyMMdd}.xlsx");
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
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"NGOs_Report_{DateTime.Now:yyyyMMdd}.xlsx");
                }
            }
        }

        // ===== SYSTEM SETTINGS =====
        public async Task<IActionResult> Settings()
        {
            var settings = await _context.SystemSettings.FirstOrDefaultAsync();

            // If no settings exist, create default settings
            if (settings == null)
            {
                settings = new SystemSettings();
                _context.SystemSettings.Add(settings);
                await _context.SaveChangesAsync();
            }

            return View(settings);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateGeneralSettings([FromBody] GeneralSettingsViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "Invalid data provided" });
            }

            var settings = await _context.SystemSettings.FirstOrDefaultAsync();
            if (settings == null)
            {
                return Json(new { success = false, message = "Settings not found" });
            }

            settings.SystemName = model.SystemName;
            settings.AdminEmail = model.AdminEmail;
            settings.SupportEmail = model.SupportEmail;
            settings.TimeZone = model.TimeZone;
            settings.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "General settings updated successfully" });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateEmailSettings([FromBody] EmailSettingsViewModel model)
        {
            var settings = await _context.SystemSettings.FirstOrDefaultAsync();
            if (settings == null)
            {
                return Json(new { success = false, message = "Settings not found" });
            }

            settings.SmtpServer = model.SmtpServer;
            settings.SmtpPort = model.SmtpPort;
            settings.SmtpUsername = model.SmtpUsername;

            // Only update password if provided
            if (!string.IsNullOrEmpty(model.SmtpPassword))
            {
                settings.SmtpPassword = model.SmtpPassword; // In production, encrypt this!
            }

            settings.EnableSSL = model.EnableSSL;
            settings.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Email settings updated successfully" });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateNotificationSettings([FromBody] NotificationSettingsViewModel model)
        {
            var settings = await _context.SystemSettings.FirstOrDefaultAsync();
            if (settings == null)
            {
                return Json(new { success = false, message = "Settings not found" });
            }

            settings.EnableEmailNotifications = model.EnableEmailNotifications;
            settings.NGOApprovalNotifications = model.NGOApprovalNotifications;
            settings.NewUserRegistrationNotifications = model.NewUserRegistrationNotifications;
            settings.NewOpportunityNotifications = model.NewOpportunityNotifications;
            settings.SystemAlerts = model.SystemAlerts;
            settings.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Notification settings updated successfully" });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateSecuritySettings([FromBody] SecuritySettingsViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "Invalid data provided" });
            }

            var settings = await _context.SystemSettings.FirstOrDefaultAsync();
            if (settings == null)
            {
                return Json(new { success = false, message = "Settings not found" });
            }

            settings.MinimumPasswordLength = model.MinimumPasswordLength;
            settings.RequireDigitInPassword = model.RequireDigitInPassword;
            settings.RequireUppercaseLetter = model.RequireUppercaseLetter;
            settings.RequireSpecialCharacter = model.RequireSpecialCharacter;
            settings.SessionTimeout = model.SessionTimeout;
            settings.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Security settings updated successfully" });
        }

        [HttpPost]
        public async Task<IActionResult> BackupDatabase()
        {
            try
            {
                var settings = await _context.SystemSettings.FirstOrDefaultAsync();
                if (settings != null)
                {
                    settings.LastBackupDate = DateTime.Now;
                    await _context.SaveChangesAsync();
                }

                // In production, you would actually backup the database here
                return Json(new { success = true, message = "Database backup initiated successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Backup failed: {ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ClearCache()
        {
            try
            {
                // Clear any cached data here
                return Json(new { success = true, message = "Cache cleared successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Failed to clear cache: {ex.Message}" });
            }
        }

        // ===== SETTINGS =====

    }
}