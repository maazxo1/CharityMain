using CharityMain.Data;
using CharityMain.Models.Entities;
using CharityMain.Models.ViewModels;
using CharityMain.Services;
using ClosedXML.Excel;  // For Excel export
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace CharityMain.Controllers
{
    [Authorize(Roles = "NGO")]
    public class NGOController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly PdfReportService _pdfService;

        public NGOController(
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
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null) return RedirectToAction("CreateProfile");

            ViewBag.ActiveOpportunities = await _context.Opportunities
                .Where(o => o.NGOId == ngo.Id && o.Status == OpportunityStatus.Active)
                .CountAsync();

            ViewBag.TotalApplications = await _context.Applications
                .Where(a => a.Opportunity.NGOId == ngo.Id)
                .CountAsync();

            ViewBag.PendingApplications = await _context.Applications
                .Where(a => a.Opportunity.NGOId == ngo.Id && a.Status == ApplicationStatus.Pending)
                .CountAsync();

            ViewBag.TotalVolunteerHours = await _context.VolunteerHours
                .Where(vh => vh.Application.Opportunity.NGOId == ngo.Id && vh.IsVerified)
                .SumAsync(vh => vh.HoursLogged);

            return View(ngo);
        }

        // ===== NGO PROFILE MANAGEMENT =====
        public async Task<IActionResult> CreateProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var existingNGO = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (existingNGO != null)
            {
                TempData["ErrorMessage"] = "You already have an NGO profile.";
                return RedirectToAction("Index");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProfile(NGO model, IFormFile? Logo, IFormFile? CoverImage)
        {
            ModelState.Remove("User");
            ModelState.Remove("UserId");
            ModelState.Remove("Opportunities");

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                TempData["ErrorMessage"] = "User session expired. Please log in again.";
                return RedirectToAction("Login", "Account");
            }

            var existingNGO = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (existingNGO != null)
            {
                TempData["ErrorMessage"] = "NGO profile already exists.";
                return RedirectToAction("Index");
            }

            if (!ModelState.IsValid)
            {
                var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                TempData["ErrorMessage"] = $"Validation errors: {errors}";
                return View(model);
            }

            try
            {
                if (Logo != null && Logo.Length > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                    var fileExtension = Path.GetExtension(Logo.FileName).ToLower();

                    if (!allowedExtensions.Contains(fileExtension))
                    {
                        TempData["ErrorMessage"] = "Invalid logo file type. Only JPG, PNG, and GIF are allowed.";
                        return View(model);
                    }

                    if (Logo.Length > 5 * 1024 * 1024)
                    {
                        TempData["ErrorMessage"] = "Logo file size must be less than 5MB.";
                        return View(model);
                    }

                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "logos");
                    Directory.CreateDirectory(uploadsFolder);

                    var uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(Logo.FileName).ToLower()}";
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await Logo.CopyToAsync(fileStream);
                    }

                    model.LogoPath = $"/Uploads/logos/{uniqueFileName}";
                }

                if (CoverImage != null && CoverImage.Length > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                    var fileExtension = Path.GetExtension(CoverImage.FileName).ToLower();

                    if (!allowedExtensions.Contains(fileExtension))
                    {
                        TempData["ErrorMessage"] = "Invalid cover image file type. Only JPG and PNG are allowed.";
                        return View(model);
                    }

                    if (CoverImage.Length > 10 * 1024 * 1024)
                    {
                        TempData["ErrorMessage"] = "Cover image file size must be less than 10MB.";
                        return View(model);
                    }

                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "covers");
                    Directory.CreateDirectory(uploadsFolder);

                    var uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(CoverImage.FileName).ToLower()}";
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await CoverImage.CopyToAsync(fileStream);
                    }

                    model.CoverImagePath = $"/Uploads/covers/{uniqueFileName}";
                }

                model.UserId = user.Id;
                model.CreatedAt = DateTime.UtcNow;
                model.IsApproved = false;
                model.IsActive = true;

                _context.NGOs.Add(model);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Your NGO profile has been created successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error creating profile: {ex.Message}";
                return View(model);
            }
        }

        public async Task<IActionResult> EditProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null)
            {
                TempData["ErrorMessage"] = "Organization profile not found.";
                return RedirectToAction("Index");
            }

            return View(ngo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(NGO model, IFormFile? Logo, IFormFile? CoverImage, bool RemoveLogo = false, bool RemoveCoverImage = false)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var existingNGO = await _context.NGOs.FirstOrDefaultAsync(n => n.Id == model.Id && n.UserId == user.Id);
            if (existingNGO == null)
            {
                TempData["ErrorMessage"] = "Organization not found.";
                return RedirectToAction("Index");
            }

            // Remove properties that shouldn't be validated
            ModelState.Remove("User");
            ModelState.Remove("UserId");
            ModelState.Remove("Opportunities");
            ModelState.Remove("CreatedAt");
            ModelState.Remove("IsApproved");
            ModelState.Remove("IsActive");

            if (!ModelState.IsValid)
            {
                var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                TempData["ErrorMessage"] = $"Validation errors: {errors}";
                return View(model);
            }

            try
            {
                if (RemoveLogo && !string.IsNullOrEmpty(existingNGO.LogoPath))
                {
                    var oldLogoPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existingNGO.LogoPath.TrimStart('/'));
                    if (System.IO.File.Exists(oldLogoPath))
                    {
                        System.IO.File.Delete(oldLogoPath);
                    }
                    existingNGO.LogoPath = null;
                }

                if (RemoveCoverImage && !string.IsNullOrEmpty(existingNGO.CoverImagePath))
                {
                    var oldCoverPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existingNGO.CoverImagePath.TrimStart('/'));
                    if (System.IO.File.Exists(oldCoverPath))
                    {
                        System.IO.File.Delete(oldCoverPath);
                    }
                    existingNGO.CoverImagePath = null;
                }

                if (Logo != null && Logo.Length > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                    var extension = Path.GetExtension(Logo.FileName).ToLower();

                    if (!allowedExtensions.Contains(extension))
                    {
                        TempData["ErrorMessage"] = "Logo must be JPG or PNG format.";
                        return View(model);
                    }

                    if (Logo.Length > 5 * 1024 * 1024)
                    {
                        TempData["ErrorMessage"] = "Logo file size must be less than 5MB.";
                        return View(model);
                    }

                    if (!string.IsNullOrEmpty(existingNGO.LogoPath))
                    {
                        var oldLogoPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existingNGO.LogoPath.TrimStart('/'));
                        if (System.IO.File.Exists(oldLogoPath))
                        {
                            System.IO.File.Delete(oldLogoPath);
                        }
                    }

                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "logos");
                    Directory.CreateDirectory(uploadsFolder);

                    var uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(Logo.FileName).ToLower()}";
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await Logo.CopyToAsync(fileStream);
                    }

                    existingNGO.LogoPath = $"/Uploads/logos/{uniqueFileName}";
                }

                if (CoverImage != null && CoverImage.Length > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                    var extension = Path.GetExtension(CoverImage.FileName).ToLower();

                    if (!allowedExtensions.Contains(extension))
                    {
                        TempData["ErrorMessage"] = "Cover image must be JPG or PNG format.";
                        return View(model);
                    }

                    if (CoverImage.Length > 10 * 1024 * 1024)
                    {
                        TempData["ErrorMessage"] = "Cover image file size must be less than 10MB.";
                        return View(model);
                    }

                    if (!string.IsNullOrEmpty(existingNGO.CoverImagePath))
                    {
                        var oldCoverPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existingNGO.CoverImagePath.TrimStart('/'));
                        if (System.IO.File.Exists(oldCoverPath))
                        {
                            System.IO.File.Delete(oldCoverPath);
                        }
                    }

                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "covers");
                    Directory.CreateDirectory(uploadsFolder);

                    var uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(CoverImage.FileName).ToLower()}";
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await CoverImage.CopyToAsync(fileStream);
                    }

                    existingNGO.CoverImagePath = $"/Uploads/covers/{uniqueFileName}";
                }

                existingNGO.OrganizationName = model.OrganizationName;
                existingNGO.Description = model.Description;
                existingNGO.Mission = model.Mission;
                existingNGO.Website = model.Website;
                existingNGO.Address = model.Address;
                existingNGO.City = model.City;
                existingNGO.Country = model.Country;
                existingNGO.ContactEmail = model.ContactEmail;
                existingNGO.Phone = model.Phone;
                existingNGO.FoundingYear = model.FoundingYear;
                existingNGO.FacebookUrl = model.FacebookUrl;
                existingNGO.TwitterUrl = model.TwitterUrl;
                existingNGO.InstagramUrl = model.InstagramUrl;
                existingNGO.LinkedInUrl = model.LinkedInUrl;

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Profile updated successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error updating profile: {ex.Message}";
                return View(model);
            }
        }

        [AllowAnonymous]
        public async Task<IActionResult> PublicProfile(int id)
        {
            var ngo = await _context.NGOs
                .Include(n => n.Opportunities.Where(o => o.Status == OpportunityStatus.Active))
                    .ThenInclude(o => o.Applications)
                .Include(n => n.Campaigns.Where(c => c.IsActive))
                    .ThenInclude(c => c.Donations)
                .FirstOrDefaultAsync(n => n.Id == id && n.IsApproved && n.IsActive);

            if (ngo == null)
            {
                TempData["ErrorMessage"] = "Organization not found.";
                return RedirectToAction("Index", "Home");
            }

            ViewBag.YearsOfOperation = ngo.FoundingYear.HasValue ? DateTime.Now.Year - ngo.FoundingYear.Value : 0;
            return View(ngo);
        }

        // ===== OPPORTUNITY MANAGEMENT =====
        public async Task<IActionResult> MyOpportunities()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Your NGO profile needs approval.";
                return RedirectToAction("Index");
            }

            var opportunities = await _context.Opportunities
                .Include(o => o.Applications)
                .Where(o => o.NGOId == ngo.Id)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            ViewBag.NGOName = ngo.OrganizationName;
            return View(opportunities);
        }

        public async Task<IActionResult> CreateOpportunity()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Your organization must be approved.";
                return RedirectToAction("Index");
            }

            return View(new Opportunity { StartDate = DateTime.Today.AddDays(7), EndDate = DateTime.Today.AddMonths(1) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOpportunity(Opportunity model, IFormFile? CoverImage)
        {
            ModelState.Remove("NGO");
            ModelState.Remove("Applications");

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Your organization must be approved.";
                return RedirectToAction("Index");
            }

            if (model.StartDate < DateTime.Today)
            {
                ModelState.AddModelError("StartDate", "Start date cannot be in the past.");
            }

            if (model.EndDate <= model.StartDate)
            {
                ModelState.AddModelError("EndDate", "End date must be after start date.");
            }

            if (!ModelState.IsValid)
            {
                var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                TempData["ErrorMessage"] = $"Validation errors: {errors}";
                return View(model);
            }

            try
            {
                if (CoverImage != null && CoverImage.Length > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                    var extension = Path.GetExtension(CoverImage.FileName).ToLower();

                    if (!allowedExtensions.Contains(extension))
                    {
                        TempData["ErrorMessage"] = "Cover image must be JPG or PNG format.";
                        return View(model);
                    }

                    if (CoverImage.Length > 10 * 1024 * 1024)
                    {
                        TempData["ErrorMessage"] = "Cover image must be less than 10MB.";
                        return View(model);
                    }

                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "opportunities");
                    Directory.CreateDirectory(uploadsFolder);

                    var uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(CoverImage.FileName).ToLower()}";
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await CoverImage.CopyToAsync(fileStream);
                    }

                    model.CoverImagePath = $"/Uploads/opportunities/{uniqueFileName}";
                }

                if (string.IsNullOrEmpty(model.Description))
                {
                    model.Description = model.FullDescription ?? model.ShortDescription ?? "No description provided";
                }

                model.NGOId = ngo.Id;
                model.CreatedAt = DateTime.UtcNow;
                model.IsActive = true;
                model.Status = OpportunityStatus.Active;
                model.CurrentVolunteers = 0;

                if (string.IsNullOrEmpty(model.RequiredSkills))
                {
                    model.RequiredSkills = "Not specified";
                }

                _context.Opportunities.Add(model);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Opportunity created successfully!";
                return RedirectToAction("MyOpportunities");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error: {ex.InnerException?.Message ?? ex.Message}";
                return View(model);
            }
        }

        public async Task<IActionResult> EditOpportunity(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null) return RedirectToAction("Index");

            var opportunity = await _context.Opportunities.FirstOrDefaultAsync(o => o.Id == id && o.NGOId == ngo.Id);
            if (opportunity == null)
            {
                TempData["ErrorMessage"] = "Opportunity not found.";
                return RedirectToAction("MyOpportunities");
            }

            return View(opportunity);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditOpportunity(Opportunity model, IFormFile? CoverImage, bool RemoveCoverImage = false)
        {
            ModelState.Remove("NGO");
            ModelState.Remove("Applications");
            ModelState.Remove("Description"); // Added to prevent validation error for Description

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null) return RedirectToAction("Index");

            var existingOpportunity = await _context.Opportunities.FirstOrDefaultAsync(o => o.Id == model.Id && o.NGOId == ngo.Id);
            if (existingOpportunity == null)
            {
                TempData["ErrorMessage"] = "Opportunity not found.";
                return RedirectToAction("MyOpportunities");
            }

            if (model.StartDate < DateTime.Today && model.StartDate != existingOpportunity.StartDate)
            {
                ModelState.AddModelError("StartDate", "Start date cannot be in the past.");
            }

            if (model.EndDate <= model.StartDate)
            {
                ModelState.AddModelError("EndDate", "End date must be after start date.");
            }

            if (!ModelState.IsValid)
            {
                var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                TempData["ErrorMessage"] = $"Validation errors: {errors}";
                return View(model);
            }

            try
            {
                if (RemoveCoverImage && !string.IsNullOrEmpty(existingOpportunity.CoverImagePath))
                {
                    var oldImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existingOpportunity.CoverImagePath.TrimStart('/'));
                    if (System.IO.File.Exists(oldImagePath))
                    {
                        System.IO.File.Delete(oldImagePath);
                    }
                    existingOpportunity.CoverImagePath = null;
                }

                if (CoverImage != null && CoverImage.Length > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                    var extension = Path.GetExtension(CoverImage.FileName).ToLower();

                    if (!allowedExtensions.Contains(extension))
                    {
                        TempData["ErrorMessage"] = "Cover image must be JPG or PNG format.";
                        return View(model);
                    }

                    if (CoverImage.Length > 10 * 1024 * 1024)
                    {
                        TempData["ErrorMessage"] = "Cover image must be less than 10MB.";
                        return View(model);
                    }

                    if (!string.IsNullOrEmpty(existingOpportunity.CoverImagePath))
                    {
                        var oldImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existingOpportunity.CoverImagePath.TrimStart('/'));
                        if (System.IO.File.Exists(oldImagePath))
                        {
                            System.IO.File.Delete(oldImagePath);
                        }
                    }

                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "opportunities");
                    Directory.CreateDirectory(uploadsFolder);

                    var uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(CoverImage.FileName).ToLower()}";
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await CoverImage.CopyToAsync(fileStream);
                    }

                    existingOpportunity.CoverImagePath = $"/Uploads/opportunities/{uniqueFileName}";
                }

                existingOpportunity.Title = model.Title;
                existingOpportunity.ShortDescription = model.ShortDescription;
                existingOpportunity.FullDescription = model.FullDescription;
                existingOpportunity.Description = model.FullDescription ?? model.ShortDescription ?? existingOpportunity.Description;
                existingOpportunity.RequiredSkills = model.RequiredSkills;
                existingOpportunity.MinVolunteers = model.MinVolunteers;
                existingOpportunity.MaxVolunteers = model.MaxVolunteers;
                existingOpportunity.StartDate = model.StartDate;
                existingOpportunity.EndDate = model.EndDate;
                existingOpportunity.TimeCommitment = model.TimeCommitment;
                existingOpportunity.Location = model.Location;
                existingOpportunity.IsRemote = model.IsRemote;
                existingOpportunity.Category = model.Category;
                existingOpportunity.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Opportunity updated successfully!";
                return RedirectToAction("MyOpportunities");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error: {ex.Message}";
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteOpportunity(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null) return RedirectToAction("Index");

            var opportunity = await _context.Opportunities
                .Include(o => o.Applications)
                .FirstOrDefaultAsync(o => o.Id == id && o.NGOId == ngo.Id);

            if (opportunity == null)
            {
                TempData["ErrorMessage"] = "Opportunity not found.";
                return RedirectToAction("MyOpportunities");
            }

            try
            {
                var hasApprovedApplications = opportunity.Applications.Any(a => a.Status == ApplicationStatus.Approved);

                if (hasApprovedApplications)
                {
                    opportunity.Status = OpportunityStatus.Cancelled;
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Opportunity cancelled (has approved volunteers).";
                }
                else
                {
                    if (!string.IsNullOrEmpty(opportunity.CoverImagePath))
                    {
                        var imagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", opportunity.CoverImagePath.TrimStart('/'));
                        if (System.IO.File.Exists(imagePath))
                        {
                            System.IO.File.Delete(imagePath);
                        }
                    }

                    _context.Opportunities.Remove(opportunity);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Opportunity deleted successfully.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error: {ex.Message}";
            }

            return RedirectToAction("MyOpportunities");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeOpportunityStatus(int id, string status)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null || !ngo.IsApproved) return RedirectToAction("Index");

            var opportunity = await _context.Opportunities.FirstOrDefaultAsync(o => o.Id == id && o.NGOId == ngo.Id);
            if (opportunity == null)
            {
                TempData["ErrorMessage"] = "Opportunity not found.";
                return RedirectToAction("MyOpportunities");
            }

            try
            {
                if (Enum.TryParse<OpportunityStatus>(status, out var newStatus))
                {
                    opportunity.Status = newStatus;
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Status changed to {newStatus}.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Invalid status.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error: {ex.Message}";
            }

            return RedirectToAction("MyOpportunities");
        }

        [AllowAnonymous]
        public async Task<IActionResult> OpportunityDetails(int id)
        {
            var opportunity = await _context.Opportunities
                .Include(o => o.NGO)
                .Include(o => o.Applications)
                .FirstOrDefaultAsync(o => o.Id == id && o.IsActive);

            if (opportunity == null)
            {
                TempData["ErrorMessage"] = "Opportunity not found.";
                return RedirectToAction("Index", "Home");
            }

            ViewBag.CurrentVolunteers = opportunity.Applications.Count(a => a.Status == ApplicationStatus.Approved);
            return View(opportunity);
        }

        // ===== APPLICATION MANAGEMENT =====
        public async Task<IActionResult> OpportunityApplications(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null || !ngo.IsApproved) return RedirectToAction("Index");

            var opportunity = await _context.Opportunities
                .Include(o => o.Applications)
                    .ThenInclude(a => a.Volunteer)
                .FirstOrDefaultAsync(o => o.Id == id && o.NGOId == ngo.Id);

            if (opportunity == null)
            {
                TempData["ErrorMessage"] = "Opportunity not found.";
                return RedirectToAction("MyOpportunities");
            }

            ViewBag.OpportunityTitle = opportunity.Title;
            ViewBag.OpportunityId = opportunity.Id;
            return View(opportunity.Applications.OrderByDescending(a => a.ApplicationDate).ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateApplicationStatus(int applicationId, string status, int opportunityId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null || !ngo.IsApproved) return RedirectToAction("Index");

            var application = await _context.Applications
                .Include(a => a.Opportunity)
                .FirstOrDefaultAsync(a => a.Id == applicationId && a.Opportunity.NGOId == ngo.Id);

            if (application == null)
            {
                TempData["ErrorMessage"] = "Application not found.";
                // Check if we came from details page
                var referer = Request.Headers["Referer"].ToString();
                if (referer.Contains("ApplicationDetails"))
                {
                    return RedirectToAction("ApplicationDetails", new { id = applicationId });
                }
                return RedirectToAction("OpportunityApplications", new { id = opportunityId });
            }

            try
            {
                if (Enum.TryParse<ApplicationStatus>(status, out var newStatus))
                {
                    var previousStatus = application.Status;
                    application.Status = newStatus;
                    application.ApprovedAt = newStatus == ApplicationStatus.Approved ? DateTime.UtcNow : null;
                    application.ApprovedBy = newStatus == ApplicationStatus.Approved ? user.Email : null;

                    if (newStatus == ApplicationStatus.Approved && previousStatus != ApplicationStatus.Approved)
                    {
                        application.Opportunity.CurrentVolunteers++;
                    }
                    else if (previousStatus == ApplicationStatus.Approved && newStatus != ApplicationStatus.Approved)
                    {
                        application.Opportunity.CurrentVolunteers = Math.Max(0, application.Opportunity.CurrentVolunteers - 1);
                    }

                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Application {newStatus.ToString().ToLower()} successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Invalid status.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error: {ex.Message}";
            }

            return RedirectToAction("OpportunityApplications", new { id = opportunityId });
        }

        // ===== VOLUNTEER HOUR MANAGEMENT =====
        public async Task<IActionResult> VolunteerHours()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null || !ngo.IsApproved) return RedirectToAction("Index");

            var volunteerHours = await _context.VolunteerHours
                .Include(vh => vh.Application)
                    .ThenInclude(a => a.Opportunity)
                .Include(vh => vh.Application)
                    .ThenInclude(a => a.Volunteer)
                .Where(vh => vh.Application.Opportunity.NGOId == ngo.Id)
                .OrderByDescending(vh => vh.ActivityDate)
                .ToListAsync();

            ViewBag.NGOName = ngo.OrganizationName;
            ViewBag.TotalHours = volunteerHours.Where(vh => vh.IsVerified).Sum(vh => vh.HoursLogged);
            ViewBag.PendingHours = volunteerHours.Where(vh => !vh.IsVerified).Count();

            return View(volunteerHours);
        }


        [HttpGet]
        public async Task<IActionResult> GetNGOChartData()
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
                if (ngo == null) return Json(new { success = false, message = "NGO not found" });

                // Get last 6 months of data
                var sixMonthsAgo = DateTime.UtcNow.AddMonths(-6);

                var opportunities = await _context.Opportunities
                    .Where(o => o.NGOId == ngo.Id && o.CreatedAt >= sixMonthsAgo)
                    .ToListAsync();

                var applications = await _context.Applications
                    .Include(a => a.Opportunity)
                    .Where(a => a.Opportunity.NGOId == ngo.Id && a.ApplicationDate >= sixMonthsAgo)
                    .ToListAsync();

                var volunteerHours = await _context.VolunteerHours
                    .Include(vh => vh.Application)
                    .ThenInclude(a => a.Opportunity)
                    .Where(vh => vh.Application.Opportunity.NGOId == ngo.Id && vh.ActivityDate >= sixMonthsAgo)
                    .ToListAsync();

                // Prepare monthly data
                var monthlyData = new List<object>();
                for (int i = 5; i >= 0; i--)
                {
                    var date = DateTime.UtcNow.AddMonths(-i);
                    var monthStr = date.ToString("MMM yyyy");

                    var monthOpps = opportunities.Count(o => o.CreatedAt.Month == date.Month && o.CreatedAt.Year == date.Year);
                    var monthApps = applications.Count(a => a.ApplicationDate.Month == date.Month && a.ApplicationDate.Year == date.Year);
                    var monthHours = volunteerHours
                        .Where(vh => vh.ActivityDate.Month == date.Month && vh.ActivityDate.Year == date.Year && vh.IsVerified)
                        .Sum(vh => vh.HoursLogged);

                    monthlyData.Add(new
                    {
                        month = monthStr,
                        opportunities = monthOpps,
                        applications = monthApps,
                        hours = monthHours
                    });
                }

                // Application status data
                var allApplications = await _context.Applications
                    .Include(a => a.Opportunity)
                    .Where(a => a.Opportunity.NGOId == ngo.Id)
                    .ToListAsync();

                var applicationStatus = new
                {
                    pending = allApplications.Count(a => a.Status == ApplicationStatus.Pending),
                    approved = allApplications.Count(a => a.Status == ApplicationStatus.Approved),
                    rejected = allApplications.Count(a => a.Status == ApplicationStatus.Rejected)
                };

                return Json(new
                {
                    success = true,
                    monthlyData = monthlyData,
                    applicationStatus = applicationStatus
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportNGOReportToExcel()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null) return RedirectToAction("Index");

            using (var workbook = new XLWorkbook())
            {
                // Summary Sheet
                var summarySheet = workbook.Worksheets.Add("Summary");
                summarySheet.Cell(1, 1).Value = "NGO Performance Report";
                summarySheet.Cell(1, 1).Style.Font.Bold = true;
                summarySheet.Cell(1, 1).Style.Font.FontSize = 16;

                summarySheet.Cell(3, 1).Value = "Organization Name:";
                summarySheet.Cell(3, 2).Value = ngo.OrganizationName;

                summarySheet.Cell(4, 1).Value = "Report Generated:";
                summarySheet.Cell(4, 2).Value = DateTime.Now.ToString("MMM dd, yyyy");

                summarySheet.Cell(6, 1).Value = "Metric";
                summarySheet.Cell(6, 2).Value = "Value";
                summarySheet.Range(6, 1, 6, 2).Style.Font.Bold = true;
                summarySheet.Range(6, 1, 6, 2).Style.Fill.BackgroundColor = XLColor.LightBlue;

                var totalOpps = await _context.Opportunities.CountAsync(o => o.NGOId == ngo.Id);
                var activeOpps = await _context.Opportunities.CountAsync(o => o.NGOId == ngo.Id && o.Status == OpportunityStatus.Active);
                var totalApps = await _context.Applications.CountAsync(a => a.Opportunity.NGOId == ngo.Id);
                var approvedApps = await _context.Applications.CountAsync(a => a.Opportunity.NGOId == ngo.Id && a.Status == ApplicationStatus.Approved);
                var totalHours = await _context.VolunteerHours
                    .Where(vh => vh.Application.Opportunity.NGOId == ngo.Id && vh.IsVerified)
                    .SumAsync(vh => (decimal?)vh.HoursLogged) ?? 0;
                var uniqueVols = await _context.Applications
                    .Where(a => a.Opportunity.NGOId == ngo.Id && a.Status == ApplicationStatus.Approved)
                    .Select(a => a.VolunteerId)
                    .Distinct()
                    .CountAsync();

                int row = 7;
                summarySheet.Cell(row++, 1).Value = "Total Opportunities"; summarySheet.Cell(row - 1, 2).Value = totalOpps;
                summarySheet.Cell(row++, 1).Value = "Active Opportunities"; summarySheet.Cell(row - 1, 2).Value = activeOpps;
                summarySheet.Cell(row++, 1).Value = "Total Applications"; summarySheet.Cell(row - 1, 2).Value = totalApps;
                summarySheet.Cell(row++, 1).Value = "Approved Applications"; summarySheet.Cell(row - 1, 2).Value = approvedApps;
                summarySheet.Cell(row++, 1).Value = "Total Volunteer Hours"; summarySheet.Cell(row - 1, 2).Value = totalHours;
                summarySheet.Cell(row++, 1).Value = "Unique Volunteers"; summarySheet.Cell(row - 1, 2).Value = uniqueVols;

                summarySheet.Columns().AdjustToContents();

                // Opportunities Sheet
                var opportunitiesSheet = workbook.Worksheets.Add("Opportunities");
                var opportunities = await _context.Opportunities
                    .Where(o => o.NGOId == ngo.Id)
                    .OrderByDescending(o => o.CreatedAt)
                    .ToListAsync();

                opportunitiesSheet.Cell(1, 1).Value = "Title";
                opportunitiesSheet.Cell(1, 2).Value = "Location";
                opportunitiesSheet.Cell(1, 3).Value = "Start Date";
                opportunitiesSheet.Cell(1, 4).Value = "End Date";
                opportunitiesSheet.Cell(1, 5).Value = "Status";
                opportunitiesSheet.Cell(1, 6).Value = "Created At";

                var oppHeaderRange = opportunitiesSheet.Range(1, 1, 1, 6);
                oppHeaderRange.Style.Font.Bold = true;
                oppHeaderRange.Style.Fill.BackgroundColor = XLColor.LightGreen;

                row = 2;
                foreach (var opp in opportunities)
                {
                    opportunitiesSheet.Cell(row, 1).Value = opp.Title;
                    opportunitiesSheet.Cell(row, 2).Value = opp.Location ?? "N/A";
                    opportunitiesSheet.Cell(row, 3).Value = opp.StartDate.ToString("yyyy-MM-dd");
                    opportunitiesSheet.Cell(row, 4).Value = opp.EndDate.ToString("yyyy-MM-dd");
                    opportunitiesSheet.Cell(row, 5).Value = opp.Status.ToString();
                    opportunitiesSheet.Cell(row, 6).Value = opp.CreatedAt.ToString("yyyy-MM-dd");
                    row++;
                }

                opportunitiesSheet.Columns().AdjustToContents();

                // Applications Sheet
                var applicationsSheet = workbook.Worksheets.Add("Applications");
                var applications = await _context.Applications
                    .Include(a => a.Volunteer)
                    .Include(a => a.Opportunity)
                    .Where(a => a.Opportunity.NGOId == ngo.Id)
                    .OrderByDescending(a => a.ApplicationDate)
                    .ToListAsync();

                applicationsSheet.Cell(1, 1).Value = "Volunteer Name";
                applicationsSheet.Cell(1, 2).Value = "Email";
                applicationsSheet.Cell(1, 3).Value = "Opportunity";
                applicationsSheet.Cell(1, 4).Value = "Application Date";
                applicationsSheet.Cell(1, 5).Value = "Status";

                var appHeaderRange = applicationsSheet.Range(1, 1, 1, 5);
                appHeaderRange.Style.Font.Bold = true;
                appHeaderRange.Style.Fill.BackgroundColor = XLColor.LightYellow;

                row = 2;
                foreach (var app in applications)
                {
                    applicationsSheet.Cell(row, 1).Value = $"{app.Volunteer.FirstName} {app.Volunteer.LastName}";
                    applicationsSheet.Cell(row, 2).Value = app.Volunteer.Email;
                    applicationsSheet.Cell(row, 3).Value = app.Opportunity.Title;
                    applicationsSheet.Cell(row, 4).Value = app.ApplicationDate.ToString("yyyy-MM-dd");
                    applicationsSheet.Cell(row, 5).Value = app.Status.ToString();
                    row++;
                }

                applicationsSheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"{ngo.OrganizationName}_Report_{DateTime.Now:yyyyMMdd}.xlsx");
                }
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportNGOReportToPDF()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null) return RedirectToAction("Index");

            // Get all required data
            var totalOpportunities = await _context.Opportunities.CountAsync(o => o.NGOId == ngo.Id);
            var activeOpportunities = await _context.Opportunities.CountAsync(o => o.NGOId == ngo.Id && o.Status == OpportunityStatus.Active);
            var totalApplications = await _context.Applications.CountAsync(a => a.Opportunity.NGOId == ngo.Id);
            var approvedApplications = await _context.Applications.CountAsync(a => a.Opportunity.NGOId == ngo.Id && a.Status == ApplicationStatus.Approved);
            var totalHours = await _context.VolunteerHours
                .Where(vh => vh.Application.Opportunity.NGOId == ngo.Id && vh.IsVerified)
                .SumAsync(vh => (decimal?)vh.HoursLogged) ?? 0;
            var uniqueVolunteers = await _context.Applications
                .Where(a => a.Opportunity.NGOId == ngo.Id && a.Status == ApplicationStatus.Approved)
                .Select(a => a.VolunteerId)
                .Distinct()
                .CountAsync();

            var opportunities = await _context.Opportunities
                .Where(o => o.NGOId == ngo.Id)
                .OrderByDescending(o => o.CreatedAt)
                .Take(10)
                .ToListAsync();

            var applications = await _context.Applications
                .Include(a => a.Volunteer)
                .Include(a => a.Opportunity)
                .Where(a => a.Opportunity.NGOId == ngo.Id)
                .OrderByDescending(a => a.ApplicationDate)
                .Take(15)
                .ToListAsync();

            // Generate PDF
            var pdfBytes = _pdfService.GenerateNGOReport(
                ngo.OrganizationName,
                totalOpportunities,
                activeOpportunities,
                totalApplications,
                approvedApplications,
                totalHours,
                uniqueVolunteers,
                opportunities,
                applications
            );

            return File(pdfBytes, "application/pdf", $"{ngo.OrganizationName}_Report_{DateTime.Now:yyyyMMdd}.pdf");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyVolunteerHours(int hourId, bool verify)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null || !ngo.IsApproved) return RedirectToAction("Index");

            var volunteerHour = await _context.VolunteerHours
                .Include(vh => vh.Application)
                    .ThenInclude(a => a.Opportunity)
                .FirstOrDefaultAsync(vh => vh.Id == hourId && vh.Application.Opportunity.NGOId == ngo.Id);

            if (volunteerHour == null)
            {
                TempData["ErrorMessage"] = "Volunteer hour record not found.";
                return RedirectToAction("VolunteerHours");
            }

            try
            {
                volunteerHour.IsVerified = verify;
                volunteerHour.VerifiedAt = verify ? DateTime.UtcNow : null;
                volunteerHour.VerifiedBy = verify ? user.Email : null;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = verify ? "Hours verified successfully." : "Verification removed.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error: {ex.Message}";
            }

            return RedirectToAction("VolunteerHours");
        }

        // ===== REPORTS =====
        public async Task<IActionResult> Reports()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null || !ngo.IsApproved) return RedirectToAction("Index");

            var report = new
            {
                TotalOpportunities = await _context.Opportunities.CountAsync(o => o.NGOId == ngo.Id),
                ActiveOpportunities = await _context.Opportunities.CountAsync(o => o.NGOId == ngo.Id && o.Status == OpportunityStatus.Active),
                TotalApplications = await _context.Applications.CountAsync(a => a.Opportunity.NGOId == ngo.Id),
                ApprovedApplications = await _context.Applications.CountAsync(a => a.Opportunity.NGOId == ngo.Id && a.Status == ApplicationStatus.Approved),
                TotalVolunteerHours = await _context.VolunteerHours.Where(vh => vh.Application.Opportunity.NGOId == ngo.Id && vh.IsVerified).SumAsync(vh => vh.HoursLogged),
                UniqueVolunteers = await _context.Applications
                    .Where(a => a.Opportunity.NGOId == ngo.Id && a.Status == ApplicationStatus.Approved)
                    .Select(a => a.VolunteerId)
                    .Distinct()
                    .CountAsync()
            };

            ViewBag.NGOName = ngo.OrganizationName;
            return View(report);
        }




        // Add these methods to NGOController.cs

        // ===== CAMPAIGN MANAGEMENT =====

        public async Task<IActionResult> Campaigns()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null || !ngo.IsApproved) return RedirectToAction("Index");

            var campaigns = await _context.Campaigns
                .Include(c => c.Donations)
                .Where(c => c.NGOId == ngo.Id)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            ViewBag.NGOId = ngo.Id;
            ViewBag.NGOName = ngo.OrganizationName;

            return View(campaigns);
        }

        // ===== CREATE CAMPAIGN =====

        [HttpGet]
        public async Task<IActionResult> CreateCampaign()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Your NGO must be approved before creating campaigns.";
                return RedirectToAction("Index");
            }

            ViewBag.NGOId = ngo.Id;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateCampaign(Campaign model, IFormFile? CampaignImage)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
                if (ngo == null || !ngo.IsApproved)
                    return Json(new { success = false, message = "NGO not approved" });

                // Validation
                if (string.IsNullOrWhiteSpace(model.Title))
                    return Json(new { success = false, message = "Title is required" });

                if (string.IsNullOrWhiteSpace(model.Description))
                    return Json(new { success = false, message = "Description is required" });

                if (model.GoalAmount <= 0)
                    return Json(new { success = false, message = "Goal amount must be greater than 0" });

                if (model.EndDate <= model.StartDate)
                    return Json(new { success = false, message = "End date must be after start date" });

                if (model.StartDate < DateTime.Now.Date)
                    return Json(new { success = false, message = "Start date cannot be in the past" });

                // Handle Image Upload
                if (CampaignImage != null && CampaignImage.Length > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                    var extension = Path.GetExtension(CampaignImage.FileName).ToLower();

                    if (!allowedExtensions.Contains(extension))
                    {
                        return Json(new { success = false, message = "Only JPG and PNG images are allowed" });
                    }

                    if (CampaignImage.Length > 5 * 1024 * 1024) // 5MB
                    {
                        return Json(new { success = false, message = "Image size must be less than 5MB" });
                    }

                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "campaigns");
                    Directory.CreateDirectory(uploadsFolder);

                    var uniqueFileName = $"{Guid.NewGuid()}{extension}";
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await CampaignImage.CopyToAsync(fileStream);
                    }

                    model.ImageUrl = $"/Uploads/campaigns/{uniqueFileName}";
                }

                model.NGOId = ngo.Id;
                model.CurrentAmount = 0;
                model.IsActive = true;
                model.CreatedAt = DateTime.Now;

                _context.Campaigns.Add(model);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Campaign created successfully!", campaignId = model.Id });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        // ===== EDIT CAMPAIGN =====

        [HttpGet]
        public async Task<IActionResult> EditCampaign(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null) return RedirectToAction("Index");

            var campaign = await _context.Campaigns
                .FirstOrDefaultAsync(c => c.Id == id && c.NGOId == ngo.Id);

            if (campaign == null)
            {
                TempData["ErrorMessage"] = "Campaign not found or access denied.";
                return RedirectToAction(nameof(Campaigns));
            }

            return View(campaign);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateCampaign(Campaign model, IFormFile? CampaignImage, bool RemoveImage = false)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
                if (ngo == null) return Json(new { success = false, message = "NGO not found" });

                var campaign = await _context.Campaigns
                    .FirstOrDefaultAsync(c => c.Id == model.Id && c.NGOId == ngo.Id);

                if (campaign == null)
                    return Json(new { success = false, message = "Campaign not found or access denied" });

                // Validation
                if (string.IsNullOrWhiteSpace(model.Title))
                    return Json(new { success = false, message = "Title is required" });

                if (string.IsNullOrWhiteSpace(model.Description))
                    return Json(new { success = false, message = "Description is required" });

                if (model.GoalAmount <= 0)
                    return Json(new { success = false, message = "Goal amount must be greater than 0" });

                if (model.EndDate <= model.StartDate)
                    return Json(new { success = false, message = "End date must be after start date" });

                // Handle Image Removal
                if (RemoveImage && !string.IsNullOrEmpty(campaign.ImageUrl))
                {
                    var oldImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", campaign.ImageUrl.TrimStart('/'));
                    if (System.IO.File.Exists(oldImagePath))
                    {
                        System.IO.File.Delete(oldImagePath);
                    }
                    campaign.ImageUrl = null;
                }

                // Handle Image Upload
                if (CampaignImage != null && CampaignImage.Length > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                    var extension = Path.GetExtension(CampaignImage.FileName).ToLower();

                    if (!allowedExtensions.Contains(extension))
                    {
                        return Json(new { success = false, message = "Only JPG and PNG images are allowed" });
                    }

                    if (CampaignImage.Length > 5 * 1024 * 1024) // 5MB
                    {
                        return Json(new { success = false, message = "Image size must be less than 5MB" });
                    }

                    // Delete old image if exists
                    if (!string.IsNullOrEmpty(campaign.ImageUrl))
                    {
                        var oldImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", campaign.ImageUrl.TrimStart('/'));
                        if (System.IO.File.Exists(oldImagePath))
                        {
                            System.IO.File.Delete(oldImagePath);
                        }
                    }

                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "campaigns");
                    Directory.CreateDirectory(uploadsFolder);

                    var uniqueFileName = $"{Guid.NewGuid()}{extension}";
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await CampaignImage.CopyToAsync(fileStream);
                    }

                    campaign.ImageUrl = $"/Uploads/campaigns/{uniqueFileName}";
                }

                // Update fields
                campaign.Title = model.Title;
                campaign.Description = model.Description;
                campaign.GoalAmount = model.GoalAmount;
                campaign.StartDate = model.StartDate;
                campaign.EndDate = model.EndDate;
                campaign.Category = model.Category;

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Campaign updated successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ToggleCampaignStatus(int id)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
                if (ngo == null) return Json(new { success = false, message = "NGO not found" });

                var campaign = await _context.Campaigns
                    .FirstOrDefaultAsync(c => c.Id == id && c.NGOId == ngo.Id);

                if (campaign == null)
                    return Json(new { success = false, message = "Campaign not found" });

                campaign.IsActive = !campaign.IsActive;
                await _context.SaveChangesAsync();

                var status = campaign.IsActive ? "activated" : "deactivated";
                return Json(new { success = true, message = $"Campaign {status} successfully!", isActive = campaign.IsActive });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteCampaign(int id)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
                if (ngo == null) return Json(new { success = false, message = "NGO not found" });

                var campaign = await _context.Campaigns
                    .Include(c => c.Donations)
                    .FirstOrDefaultAsync(c => c.Id == id && c.NGOId == ngo.Id);

                if (campaign == null)
                    return Json(new { success = false, message = "Campaign not found" });

                if (campaign.Donations.Any())
                    return Json(new { success = false, message = "Cannot delete campaign with existing donations" });

                _context.Campaigns.Remove(campaign);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Campaign deleted successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> CampaignDonations(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null) return RedirectToAction("Index");

            var campaign = await _context.Campaigns
                .Include(c => c.Donations)
                .ThenInclude(d => d.Donor)
                .FirstOrDefaultAsync(c => c.Id == id && c.NGOId == ngo.Id);

            if (campaign == null)
            {
                TempData["ErrorMessage"] = "Campaign not found.";
                return RedirectToAction(nameof(Campaigns));
            }

            ViewBag.TotalDonations = campaign.Donations.Count;
            ViewBag.TotalAmount = campaign.Donations.Sum(d => d.Amount);
            ViewBag.CampaignTitle = campaign.Title;

            return View(campaign.Donations.OrderByDescending(d => d.DonatedAt).ToList());
        }



        // ===== APPLICATION DETAILS VIEW =====
        public async Task<IActionResult> ApplicationDetails(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (ngo == null || !ngo.IsApproved) return RedirectToAction("Index");

            // Get the application with all related data
            var application = await _context.Applications
                .Include(a => a.Volunteer)
                .Include(a => a.Opportunity)
                    .ThenInclude(o => o.NGO)
                .FirstOrDefaultAsync(a => a.Id == id && a.Opportunity.NGOId == ngo.Id);

            if (application == null)
            {
                TempData["ErrorMessage"] = "Application not found.";
                return RedirectToAction("MyOpportunities");
            }

            // Get volunteer statistics
            var volunteerStats = await _context.Applications
                .Where(a => a.VolunteerId == application.VolunteerId)
                .GroupBy(a => a.VolunteerId)
                .Select(g => new
                {
                    TotalApplications = g.Count(),
                    ApprovedApplications = g.Count(a => a.Status == ApplicationStatus.Approved)
                })
                .FirstOrDefaultAsync();

            ViewBag.TotalApplications = volunteerStats?.TotalApplications ?? 0;
            ViewBag.ApprovedApplications = volunteerStats?.ApprovedApplications ?? 0;

            return View(application);
        }




    }
}