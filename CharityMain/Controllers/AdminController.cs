using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using CharityMain.Models.Entities;
using CharityMain.Data;
using Microsoft.EntityFrameworkCore;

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

        // Basic Admin Dashboard - Just show counts for now
        public async Task<IActionResult> Index()
        {
            // Simple dashboard data
            ViewBag.TotalUsers = await _userManager.Users.CountAsync();
            ViewBag.TotalNGOs = await _context.NGOs.CountAsync();

            // Count users by role
            var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
            var ngoUsers = await _userManager.GetUsersInRoleAsync("NGO");
            var volunteerUsers = await _userManager.GetUsersInRoleAsync("Volunteer");
            var donorUsers = await _userManager.GetUsersInRoleAsync("Donor");

            ViewBag.TotalAdmins = adminUsers.Count;
            ViewBag.TotalNGOUsers = ngoUsers.Count;
            ViewBag.TotalVolunteers = volunteerUsers.Count;
            ViewBag.TotalDonors = donorUsers.Count;

            return View();
        }

        // User Management Page
        public async Task<IActionResult> Users()
        {
            // Get all users with their roles from the summary table
            var usersWithRoles = await _context.UserRolesSummary.ToListAsync();

            return View(usersWithRoles);
        }

        // Get User Details (AJAX endpoint)
        [HttpGet]
        public async Task<IActionResult> GetUserDetails(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Json(new { success = false, message = "User not found" });
            }

            // Get user roles
            var roles = await _userManager.GetRolesAsync(user);

            // Get additional info based on role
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

        // Activate User
        [HttpPost]
        public async Task<IActionResult> ActivateUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null)
            {
                user.IsActive = true;
                await _userManager.UpdateAsync(user);
                TempData["SuccessMessage"] = $"User {user.FirstName} {user.LastName} has been activated.";
            }
            else
            {
                TempData["ErrorMessage"] = "User not found.";
            }

            return RedirectToAction("Users");
        }

        // Deactivate User
        [HttpPost]
        public async Task<IActionResult> DeactivateUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null)
            {
                // Don't allow deactivating yourself
                var currentUser = await _userManager.GetUserAsync(User);
                if (user.Id == currentUser.Id)
                {
                    TempData["ErrorMessage"] = "You cannot deactivate your own account.";
                }
                else
                {
                    user.IsActive = false;
                    await _userManager.UpdateAsync(user);
                    TempData["SuccessMessage"] = $"User {user.FirstName} {user.LastName} has been deactivated.";
                }
            }
            else
            {
                TempData["ErrorMessage"] = "User not found.";
            }

            return RedirectToAction("Users");
        }

        [HttpGet]
        public IActionResult TestUser()
        {
            return Json(new
            {
                success = true,
                message = "Test endpoint working",
                timestamp = DateTime.Now.ToString()
            });
        }

        // ===== NGO MANAGEMENT =====

        // NGO Management Page
        public async Task<IActionResult> NGOs()
        {
            var ngos = await _context.NGOs
                .Include(n => n.User)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            return View(ngos);
        }

        // Get NGO Details (AJAX endpoint) - Only using existing properties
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
                            Phone = ngo.User.PhoneNumber ?? "Not provided",
                            RegisteredAt = ngo.User.CreatedAt.ToString("MMM dd, yyyy hh:mm tt")
                        }
                    }
                };

                return Json(ngoDetails);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        // Simple Approve NGO - Only changes IsApproved
        [HttpPost]
        public async Task<IActionResult> ApproveNGO(int ngoId)
        {
            try
            {
                var ngo = await _context.NGOs.FindAsync(ngoId);
                if (ngo == null)
                {
                    TempData["ErrorMessage"] = "NGO not found.";
                    return RedirectToAction("NGOs");
                }

                ngo.IsApproved = true;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"NGO '{ngo.OrganizationName}' has been approved successfully.";
                return RedirectToAction("NGOs");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error approving NGO: {ex.Message}";
                return RedirectToAction("NGOs");
            }
        }

        // Simple Reject NGO - Sets IsApproved to false
        [HttpPost]
        public async Task<IActionResult> RejectNGO(int ngoId)
        {
            try
            {
                var ngo = await _context.NGOs.FindAsync(ngoId);
                if (ngo == null)
                {
                    TempData["ErrorMessage"] = "NGO not found.";
                    return RedirectToAction("NGOs");
                }

                ngo.IsApproved = false;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"NGO '{ngo.OrganizationName}' has been rejected.";
                return RedirectToAction("NGOs");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error rejecting NGO: {ex.Message}";
                return RedirectToAction("NGOs");
            }
        }
    }
}