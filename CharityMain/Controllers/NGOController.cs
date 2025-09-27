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
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null)
            {
                return RedirectToAction("CreateProfile");
            }

            // Pass NGO info to dashboard with real opportunity data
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

        // GET: Create Profile
        public async Task<IActionResult> CreateProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Check if profile already exists
            var existingNGO = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (existingNGO != null)
            {
                TempData["ErrorMessage"] = "You already have an NGO profile.";
                return RedirectToAction("Index");
            }

            return View();
        }

        // POST: Create Profile (WITH FILE UPLOAD) - ONLY ONE METHOD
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

            // Check if NGO profile already exists
            var existingNGO = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
            if (existingNGO != null)
            {
                TempData["ErrorMessage"] = "NGO profile already exists.";
                return RedirectToAction("Index");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Handle Logo Upload
                    if (Logo != null && Logo.Length > 0)
                    {
                        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                        var fileExtension = Path.GetExtension(Logo.FileName).ToLower();

                        if (!allowedExtensions.Contains(fileExtension))
                        {
                            TempData["ErrorMessage"] = "Invalid logo file type. Only JPG, PNG, and GIF are allowed.";
                            return View(model);
                        }

                        if (Logo.Length > 5 * 1024 * 1024) // 5MB limit
                        {
                            TempData["ErrorMessage"] = "Logo file size must be less than 5MB.";
                            return View(model);
                        }

                        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "logos");
                        Directory.CreateDirectory(uploadsFolder);

                        var uniqueFileName = $"{Guid.NewGuid()}_{Logo.FileName}";
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await Logo.CopyToAsync(fileStream);
                        }

                        model.LogoPath = $"/uploads/logos/{uniqueFileName}";
                    }

                    // Handle Cover Image Upload
                    if (CoverImage != null && CoverImage.Length > 0)
                    {
                        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                        var fileExtension = Path.GetExtension(CoverImage.FileName).ToLower();

                        if (!allowedExtensions.Contains(fileExtension))
                        {
                            TempData["ErrorMessage"] = "Invalid cover image file type. Only JPG and PNG are allowed.";
                            return View(model);
                        }

                        if (CoverImage.Length > 10 * 1024 * 1024) // 10MB limit
                        {
                            TempData["ErrorMessage"] = "Cover image file size must be less than 10MB.";
                            return View(model);
                        }

                        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "covers");
                        Directory.CreateDirectory(uploadsFolder);

                        var uniqueFileName = $"{Guid.NewGuid()}_{CoverImage.FileName}";
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await CoverImage.CopyToAsync(fileStream);
                        }

                        model.CoverImagePath = $"/uploads/covers/{uniqueFileName}";
                    }

                    model.UserId = user.Id;
                    model.CreatedAt = DateTime.UtcNow;
                    model.IsApproved = false;
                    model.IsActive = true;

                    _context.NGOs.Add(model);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Your NGO profile has been created successfully! It will be reviewed by our team within 1-2 business days.";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = $"Error creating profile: {ex.Message}";
                }
            }

            return View(model);
        }

        // GET: Public Profile (Accessible to everyone)
        [AllowAnonymous]
        public async Task<IActionResult> PublicProfile(int id)
        {
            var ngo = await _context.NGOs
                .Include(n => n.Opportunities.Where(o => o.Status == OpportunityStatus.Active))
                .FirstOrDefaultAsync(n => n.Id == id && n.IsApproved && n.IsActive);

            if (ngo == null)
            {
                TempData["ErrorMessage"] = "Organization not found or not available.";
                return RedirectToAction("Index", "Home");
            }

            // Calculate years of operation
            ViewBag.YearsOfOperation = ngo.FoundingYear.HasValue ?
                DateTime.Now.Year - ngo.FoundingYear.Value : 0;

            return View(ngo);
        }

        // ===== OPPORTUNITY MANAGEMENT =====

        // GET: My Opportunities
        public async Task<IActionResult> MyOpportunities()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Your NGO profile needs to be approved before you can manage opportunities.";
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

        // GET: Create Opportunity
        public async Task<IActionResult> CreateOpportunity()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Your NGO profile needs to be approved before you can create opportunities.";
                return RedirectToAction("Index");
            }

            var opportunity = new Opportunity
            {
                StartDate = DateTime.Today.AddDays(7),
                EndDate = DateTime.Today.AddMonths(1)
            };

            return View(opportunity);
        }

        // POST: Create Opportunity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOpportunity(Opportunity model)
        {
            ModelState.Remove("NGO");
            ModelState.Remove("Applications");

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Your NGO profile needs to be approved before you can create opportunities.";
                return RedirectToAction("Index");
            }

            // Custom validation
            if (model.StartDate < DateTime.Today)
            {
                ModelState.AddModelError("StartDate", "Start date cannot be in the past.");
            }

            if (model.EndDate <= model.StartDate)
            {
                ModelState.AddModelError("EndDate", "End date must be after start date.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    model.NGOId = ngo.Id;
                    model.CreatedAt = DateTime.UtcNow;
                    model.Status = OpportunityStatus.Active;
                    model.CurrentVolunteers = 0;

                    _context.Opportunities.Add(model);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Opportunity created successfully!";
                    return RedirectToAction("MyOpportunities");
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = $"Error creating opportunity: {ex.Message}";
                }
            }

            return View(model);
        }

        // GET: Edit Opportunity
        public async Task<IActionResult> EditOpportunity(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Access denied.";
                return RedirectToAction("Index");
            }

            var opportunity = await _context.Opportunities
                .FirstOrDefaultAsync(o => o.Id == id && o.NGOId == ngo.Id);

            if (opportunity == null)
            {
                TempData["ErrorMessage"] = "Opportunity not found.";
                return RedirectToAction("MyOpportunities");
            }

            return View(opportunity);
        }

        // POST: Edit Opportunity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditOpportunity(int id, Opportunity model)
        {
            ModelState.Remove("NGO");
            ModelState.Remove("Applications");

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Access denied.";
                return RedirectToAction("Index");
            }

            var opportunity = await _context.Opportunities
                .FirstOrDefaultAsync(o => o.Id == id && o.NGOId == ngo.Id);

            if (opportunity == null)
            {
                TempData["ErrorMessage"] = "Opportunity not found.";
                return RedirectToAction("MyOpportunities");
            }

            // Custom validation
            if (model.StartDate < DateTime.Today && model.StartDate != opportunity.StartDate)
            {
                ModelState.AddModelError("StartDate", "Start date cannot be in the past.");
            }

            if (model.EndDate <= model.StartDate)
            {
                ModelState.AddModelError("EndDate", "End date must be after start date.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    opportunity.Title = model.Title;
                    opportunity.Description = model.Description;
                    opportunity.RequiredSkills = model.RequiredSkills;
                    opportunity.Location = model.Location;
                    opportunity.StartDate = model.StartDate;
                    opportunity.EndDate = model.EndDate;
                    opportunity.MaxVolunteers = model.MaxVolunteers;
                    opportunity.Status = model.Status;

                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Opportunity updated successfully!";
                    return RedirectToAction("MyOpportunities");
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = $"Error updating opportunity: {ex.Message}";
                }
            }

            return View(model);
        }

        // POST: Delete Opportunity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteOpportunity(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Access denied.";
                return RedirectToAction("Index");
            }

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
                    TempData["SuccessMessage"] = "Opportunity has been cancelled (since it has approved volunteers).";
                }
                else
                {
                    _context.Opportunities.Remove(opportunity);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Opportunity deleted successfully.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting opportunity: {ex.Message}";
            }

            return RedirectToAction("MyOpportunities");
        }

        // POST: Change Opportunity Status
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeOpportunityStatus(int id, string status)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Access denied.";
                return RedirectToAction("Index");
            }

            var opportunity = await _context.Opportunities
                .FirstOrDefaultAsync(o => o.Id == id && o.NGOId == ngo.Id);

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

                    TempData["SuccessMessage"] = $"Opportunity status changed to {newStatus}.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Invalid status.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error changing status: {ex.Message}";
            }

            return RedirectToAction("MyOpportunities");
        }

        // ===== APPLICATION MANAGEMENT =====

        // GET: View Applications for an Opportunity
        public async Task<IActionResult> OpportunityApplications(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Access denied.";
                return RedirectToAction("Index");
            }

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

        // POST: Update Application Status
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateApplicationStatus(int applicationId, string status, int opportunityId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Access denied.";
                return RedirectToAction("Index");
            }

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

                    // Update volunteer count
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
                TempData["ErrorMessage"] = $"Error updating application: {ex.Message}";
            }

            return RedirectToAction("OpportunityApplications", new { id = opportunityId });
        }

        // ===== VOLUNTEER HOUR MANAGEMENT =====

        // GET: Volunteer Hours for NGO
        public async Task<IActionResult> VolunteerHours()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Access denied.";
                return RedirectToAction("Index");
            }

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

        // POST: Verify Volunteer Hours
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyVolunteerHours(int hourId, bool verify)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Access denied.";
                return RedirectToAction("Index");
            }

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

                TempData["SuccessMessage"] = verify ?
                    "Volunteer hours verified successfully." :
                    "Volunteer hours verification removed.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error updating verification: {ex.Message}";
            }

            return RedirectToAction("VolunteerHours");
        }

        // ===== REPORTING & ANALYTICS =====

        // GET: NGO Reports
        public async Task<IActionResult> Reports()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Access denied.";
                return RedirectToAction("Index");
            }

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