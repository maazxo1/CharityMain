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

        // EXISTING CODE - Dashboard
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null)
            {
                // NGO hasn't completed profile setup yet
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

            return View(ngo);
        }

        // EXISTING CODE - CreateProfile (keeping as is)
        public IActionResult CreateProfile()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateProfile(NGO model)
        {
            // Remove validation errors for fields not in the form
            ModelState.Remove("User");
            ModelState.Remove("UserId");
            ModelState.Remove("Opportunities");

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                TempData["ErrorMessage"] = "User session expired. Please log in again.";
                return RedirectToAction("Login", "Account");
            }

            if (ModelState.IsValid)
            {
                // Check if NGO profile already exists
                var existingNGO = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
                if (existingNGO != null)
                {
                    TempData["ErrorMessage"] = "NGO profile already exists.";
                    return RedirectToAction("Index");
                }

                try
                {
                    // Create new NGO profile
                    var ngo = new NGO
                    {
                        UserId = user.Id,
                        OrganizationName = model.OrganizationName,
                        Description = model.Description,
                        Mission = model.Mission ?? string.Empty,
                        Website = model.Website,
                        Address = model.Address,
                        City = model.City,
                        Country = model.Country,
                        PostalCode = model.PostalCode,
                        IsApproved = false,
                        CreatedAt = DateTime.UtcNow,
                        IsActive = true,
                        LogoPath = null
                    };

                    _context.NGOs.Add(ngo);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Profile submitted successfully! Your organization will be reviewed and approved by our admin team.";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = $"Error creating profile: {ex.Message}";
                }
            }

            return View(model);
        }

        // NEW METHODS FOR OPPORTUNITY MANAGEMENT

        // GET: My Opportunities
        public async Task<IActionResult> MyOpportunities()
        {
            var user = await _userManager.GetUserAsync(User);
            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Your NGO profile needs to be approved before you can manage opportunities.";
                return RedirectToAction("Index");
            }

            var opportunities = await _context.Opportunities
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
            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null || !ngo.IsApproved)
            {
                TempData["ErrorMessage"] = "Your NGO profile needs to be approved before you can create opportunities.";
                return RedirectToAction("Index");
            }

            // Set default values
            var opportunity = new Opportunity
            {
                StartDate = DateTime.Today.AddDays(7), // Default to 1 week from now
                EndDate = DateTime.Today.AddMonths(1)  // Default to 1 month from now
            };

            return View(opportunity);
        }

        // POST: Create Opportunity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOpportunity(Opportunity model)
        {
            // Remove validation errors for fields not in the form
            ModelState.Remove("NGO");
            ModelState.Remove("Applications");

            var user = await _userManager.GetUserAsync(User);
            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId ==  user.Id);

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
            // Remove validation errors for fields not in the form
            ModelState.Remove("NGO");
            ModelState.Remove("Applications");

            var user = await _userManager.GetUserAsync(User);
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
                    // Update fields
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
                // Check if there are approved applications
                var hasApprovedApplications = opportunity.Applications.Any(a => a.Status == ApplicationStatus.Approved);

                if (hasApprovedApplications)
                {
                    // Don't delete, just mark as cancelled
                    opportunity.Status = OpportunityStatus.Cancelled;
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Opportunity has been cancelled (since it has approved volunteers).";
                }
                else
                {
                    // Safe to delete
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
    }
}