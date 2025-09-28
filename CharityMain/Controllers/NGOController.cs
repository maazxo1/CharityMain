using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using CharityMain.Models.Entities;
using CharityMain.Data;
using Microsoft.EntityFrameworkCore;

namespace CharityMain.Controllers
{
    [Authorize(Roles = "NGO")]
    public class NGOController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public NGOController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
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

                    var uniqueFileName = $"{Guid.NewGuid()}_{Logo.FileName}";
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

                    var uniqueFileName = $"{Guid.NewGuid()}_{CoverImage.FileName}";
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

                    var uniqueFileName = $"{Guid.NewGuid()}_{Logo.FileName}";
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

                    var uniqueFileName = $"{Guid.NewGuid()}_{CoverImage.FileName}";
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

                    var uniqueFileName = $"{Guid.NewGuid()}_{CoverImage.FileName}";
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

                    var uniqueFileName = $"{Guid.NewGuid()}_{CoverImage.FileName}";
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
    }
}