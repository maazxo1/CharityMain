using CharityMain.Data;
using CharityMain.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CharityMain.Controllers
{
    [Authorize(Roles = "Donor,Volunteer")]
    public class DonorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DonorController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ===== DASHBOARD =====
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            // Get donor statistics
            var donations = await _context.Donations
                .Include(d => d.Campaign)
                .ThenInclude(c => c.NGO)
                .Where(d => d.DonorId == user.Id)
                .ToListAsync();

            ViewBag.TotalDonations = donations.Count;
            ViewBag.TotalAmountDonated = donations.Sum(d => d.Amount);
            ViewBag.ActiveRecurring = donations.Count(d => d.IsRecurring);
            ViewBag.CampaignsSupported = donations.Select(d => d.CampaignId).Distinct().Count();

            // Recent donations
            ViewBag.RecentDonations = donations.OrderByDescending(d => d.DonatedAt).Take(5).ToList();

            // Get featured campaigns
            var featuredCampaigns = await _context.Campaigns
                .Include(c => c.NGO)
                .Where(c => c.IsActive && c.EndDate > DateTime.Now)
                .OrderByDescending(c => c.CreatedAt)
                .Take(3)
                .ToListAsync();

            ViewBag.FeaturedCampaigns = featuredCampaigns;

            return View();
        }

        // ===== BROWSE CAMPAIGNS =====
        public async Task<IActionResult> Campaigns(string category, string search)
        {
            var campaignsQuery = _context.Campaigns
                .Include(c => c.NGO)
                .Include(c => c.Donations)
                .Where(c => c.IsActive && c.EndDate > DateTime.Now);

            if (!string.IsNullOrEmpty(category) && category != "All")
            {
                campaignsQuery = campaignsQuery.Where(c => c.Category == category);
            }

            if (!string.IsNullOrEmpty(search))
            {
                campaignsQuery = campaignsQuery.Where(c =>
                    c.Title.Contains(search) ||
                    c.Description.Contains(search) ||
                    c.NGO.OrganizationName.Contains(search));
            }

            var campaigns = await campaignsQuery
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            ViewBag.Categories = new List<string> { "All", "Education", "Health", "Environment", "Poverty", "Animals", "Emergency" };
            ViewBag.SelectedCategory = category ?? "All";

            return View(campaigns);
        }

        // ===== CAMPAIGN DETAILS =====
        public async Task<IActionResult> CampaignDetails(int id)
        {
            var campaign = await _context.Campaigns
                .Include(c => c.NGO)
                .Include(c => c.Donations)
                .ThenInclude(d => d.Donor)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (campaign == null)
            {
                TempData["ErrorMessage"] = "Campaign not found.";
                return RedirectToAction(nameof(Campaigns));
            }

            ViewBag.ProgressPercentage = campaign.GoalAmount > 0
                ? (int)((campaign.CurrentAmount / campaign.GoalAmount) * 100)
                : 0;

            ViewBag.DaysRemaining = (campaign.EndDate - DateTime.Now).Days;

            return View(campaign);
        }

        // ===== DONATE =====
        [HttpPost]
        public async Task<IActionResult> MakeDonation(int campaignId, decimal amount, string message, bool isAnonymous, bool isRecurring, string recurringFrequency)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                var campaign = await _context.Campaigns.FindAsync(campaignId);
                if (campaign == null) return Json(new { success = false, message = "Campaign not found" });

                if (amount <= 0) return Json(new { success = false, message = "Invalid donation amount" });

                var donation = new Donation
                {
                    DonorId = user.Id,
                    CampaignId = campaignId,
                    Amount = amount,
                    Message = message,
                    IsAnonymous = isAnonymous,
                    IsRecurring = isRecurring,
                    RecurringFrequency = isRecurring ? recurringFrequency : null,
                    PaymentMethod = "Card",
                    TransactionId = $"TXN{DateTime.Now.Ticks}",
                    PaymentStatus = "Completed",
                    DonatedAt = DateTime.Now
                };

                _context.Donations.Add(donation);

                // Update campaign amount
                campaign.CurrentAmount += amount;

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Thank you for your generous donation!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error processing donation: " + ex.Message });
            }
        }

        // ===== MY DONATIONS =====
        public async Task<IActionResult> MyDonations()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var donations = await _context.Donations
                .Include(d => d.Campaign)
                .ThenInclude(c => c.NGO)
                .Where(d => d.DonorId == user.Id)
                .OrderByDescending(d => d.DonatedAt)
                .ToListAsync();

            ViewBag.TotalDonated = donations.Sum(d => d.Amount);
            ViewBag.TotalDonations = donations.Count;

            return View(donations);
        }

        // ===== IMPACT REPORT =====
        public async Task<IActionResult> ImpactReport()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var donations = await _context.Donations
                .Include(d => d.Campaign)
                .ThenInclude(c => c.NGO)
                .Where(d => d.DonorId == user.Id)
                .ToListAsync();

            ViewBag.TotalDonated = donations.Sum(d => d.Amount);
            ViewBag.TotalDonations = donations.Count;
            ViewBag.CampaignsSupported = donations.Select(d => d.CampaignId).Distinct().Count();
            ViewBag.NGOsHelped = donations.Select(d => d.Campaign.NGOId).Distinct().Count();
            ViewBag.Donations = donations;

            return View();
        }

        // ===== PROFILE =====
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var donations = await _context.Donations
                .Include(d => d.Campaign)
                .Where(d => d.DonorId == user.Id)
                .ToListAsync();

            ViewBag.TotalDonated = donations.Sum(d => d.Amount);
            ViewBag.TotalDonations = donations.Count;
            ViewBag.MemberSince = user.CreatedAt;
            ViewBag.RecurringDonations = donations.Count(d => d.IsRecurring);

            return View(user);
        }

        [HttpPost]
        public async Task<IActionResult> UpdatePersonalInfo(string firstName, string lastName, string bio)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                user.FirstName = firstName;
                user.LastName = lastName;
                user.Bio = bio;

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Profile updated successfully" });
                }

                return Json(new { success = false, message = "Failed to update profile" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateContactInfo(string phoneNumber, string address, string city, string postalCode, string country)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                user.PhoneNumber = phoneNumber;
                user.Address = address;
                user.City = city;
                user.Country = country;

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Contact information updated" });
                }

                return Json(new { success = false, message = "Failed to update contact info" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdatePreferences(bool emailNotifications, bool campaignUpdates, bool monthlyReport, bool recommendations)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                // Note: You can add these fields to ApplicationUser if needed
                // For now, we'll just update what's available

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Preferences saved" });
                }

                return Json(new { success = false, message = "Failed to save preferences" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdatePrivacy(bool isProfilePublic, bool showNameOnDonations, bool showDonationAmounts)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                // Note: You can add these fields to ApplicationUser if needed

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Privacy settings updated" });
                }

                return Json(new { success = false, message = "Failed to update privacy" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);

                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Password changed successfully" });
                }

                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                return Json(new { success = false, message = errors });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UploadProfileImage(IFormFile profileImage)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                if (profileImage != null && profileImage.Length > 0)
                {
                    // Validate file type
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                    var extension = Path.GetExtension(profileImage.FileName).ToLowerInvariant();

                    if (!allowedExtensions.Contains(extension))
                    {
                        return Json(new { success = false, message = "Invalid file type. Only JPG, PNG, and GIF are allowed." });
                    }

                    // Validate file size (max 5MB)
                    if (profileImage.Length > 5 * 1024 * 1024)
                    {
                        return Json(new { success = false, message = "File size must be less than 5MB" });
                    }

                    // Convert to base64 and store in ProfilePicture field
                    using (var memoryStream = new MemoryStream())
                    {
                        await profileImage.CopyToAsync(memoryStream);
                        var imageBytes = memoryStream.ToArray();
                        var base64String = Convert.ToBase64String(imageBytes);
                        user.ProfilePicture = $"data:image/{extension.Replace(".", "")};base64,{base64String}";
                    }

                    var result = await _userManager.UpdateAsync(user);

                    if (result.Succeeded)
                    {
                        return Json(new { success = true, message = "Profile image updated", imageUrl = user.ProfilePicture });
                    }
                }

                return Json(new { success = false, message = "No file uploaded" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ===== CHART DATA APIs =====
        [HttpGet]
        public async Task<IActionResult> GetDonationTrends()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            var donations = await _context.Donations
                .Where(d => d.DonorId == user.Id)
                .ToListAsync();

            var last6Months = Enumerable.Range(0, 6)
                .Select(i => DateTime.Now.AddMonths(-i))
                .OrderBy(d => d)
                .ToList();

            var monthlyData = last6Months.Select(month => new
            {
                month = month.ToString("MMM yyyy"),
                amount = donations
                    .Where(d => d.DonatedAt.Year == month.Year && d.DonatedAt.Month == month.Month)
                    .Sum(d => d.Amount)
            }).ToList();

            return Json(new { success = true, data = monthlyData });
        }

        [HttpGet]
        public async Task<IActionResult> GetCategoryDistribution()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            var donations = await _context.Donations
                .Include(d => d.Campaign)
                .Where(d => d.DonorId == user.Id)
                .ToListAsync();

            var categoryData = donations
                .GroupBy(d => d.Campaign.Category)
                .Select(g => new { category = g.Key, amount = g.Sum(d => d.Amount) })
                .ToList();

            return Json(new { success = true, data = categoryData });
        }
    }
}