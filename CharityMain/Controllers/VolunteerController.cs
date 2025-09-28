using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CharityMain.Data;
using CharityMain.Models.Entities;

namespace CharityMain.Controllers
{
    [Authorize(Roles = "Volunteer")]
    public class VolunteerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VolunteerController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ===== VOLUNTEER DASHBOARD =====
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            // Get basic statistics for the dashboard
            var userId = user.Id;

            var totalApplications = await _context.Applications
                .CountAsync(a => a.VolunteerId == userId);

            var approvedApplications = await _context.Applications
                .CountAsync(a => a.VolunteerId == userId && a.Status == ApplicationStatus.Approved);

            var pendingApplications = await _context.Applications
                .CountAsync(a => a.VolunteerId == userId && a.Status == ApplicationStatus.Pending);

            var totalHoursLogged = await _context.VolunteerHours
                .Where(vh => vh.Application.VolunteerId == userId && vh.IsVerified)
                .SumAsync(vh => (decimal?)vh.HoursLogged) ?? 0;

            // Pass data to view
            ViewBag.VolunteerName = $"{user.FirstName} {user.LastName}";
            ViewBag.TotalApplications = totalApplications;
            ViewBag.ApprovedApplications = approvedApplications;
            ViewBag.PendingApplications = pendingApplications;
            ViewBag.TotalHours = totalHoursLogged;

            return View();
        }

        // ===== BROWSE OPPORTUNITIES =====
        public async Task<IActionResult> BrowseOpportunities(string search = "", string category = "", string location = "")
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            // Get all active opportunities from approved NGOs
            var opportunitiesQuery = _context.Opportunities
                .Include(o => o.NGO)
                .Include(o => o.Applications)
                .Where(o => o.Status == OpportunityStatus.Active &&
                           o.NGO.IsApproved &&
                           o.StartDate > DateTime.Now)
                .AsQueryable();

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                opportunitiesQuery = opportunitiesQuery.Where(o =>
                    o.Title.Contains(search) ||
                    o.Description.Contains(search) ||
                    o.NGO.OrganizationName.Contains(search));
            }

            // Apply category filter
            if (!string.IsNullOrEmpty(category))
            {
                opportunitiesQuery = opportunitiesQuery.Where(o => o.Category == category);
            }

            // Apply location filter
            if (!string.IsNullOrEmpty(location))
            {
                opportunitiesQuery = opportunitiesQuery.Where(o => o.Location.Contains(location));
            }

            var opportunities = await opportunitiesQuery
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            // Get unique categories and locations for filter dropdowns - FIXED
            ViewBag.Categories = await _context.Opportunities
    .Where(o => o.Status == OpportunityStatus.Active &&
               o.NGO.IsApproved &&
               !string.IsNullOrEmpty(o.Category))
    .Select(o => o.Category)
    .Distinct()
    .ToListAsync() ?? new List<string>();

            ViewBag.Locations = await _context.Opportunities
                .Where(o => o.Status == OpportunityStatus.Active &&
                           o.NGO.IsApproved)
                .Select(o => o.Location)
                .Distinct()
                .ToListAsync() ?? new List<string>();

            // Pass current filter values
            ViewBag.CurrentSearch = search ?? "";
            ViewBag.CurrentCategory = category ?? "";
            ViewBag.CurrentLocation = location ?? "";
            ViewBag.TotalOpportunities = opportunities.Count;

            return View(opportunities);
        }

        // ===== OPPORTUNITY DETAILS =====
        public async Task<IActionResult> OpportunityDetails(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var opportunity = await _context.Opportunities
                .Include(o => o.NGO)
                .Include(o => o.Applications)
                    .ThenInclude(a => a.Volunteer)
                .FirstOrDefaultAsync(o => o.Id == id &&
                                   o.Status == OpportunityStatus.Active &&
                                   o.NGO.IsApproved);

            if (opportunity == null)
            {
                TempData["ErrorMessage"] = "Opportunity not found or no longer available.";
                return RedirectToAction("BrowseOpportunities");
            }

            // Check if user has already applied
            var existingApplication = await _context.Applications
                .FirstOrDefaultAsync(a => a.OpportunityId == id && a.VolunteerId == user.Id);

            // Calculate spots remaining
            var currentVolunteers = opportunity.Applications?.Count(a => a.Status == ApplicationStatus.Approved) ?? 0;
            var spotsLeft = opportunity.MaxVolunteers - currentVolunteers;

            // Pass data to view
            ViewBag.ExistingApplication = existingApplication;
            ViewBag.SpotsLeft = spotsLeft;
            ViewBag.CurrentVolunteers = currentVolunteers;
            ViewBag.CanApply = existingApplication == null && spotsLeft > 0 && opportunity.StartDate > DateTime.Now;

            return View(opportunity);
        }

        // ===== APPLY FOR OPPORTUNITY =====
        // ===== APPLY FOR OPPORTUNITY =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyForOpportunity(Application application)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            try
            {
                // Check if opportunity exists and is still available
                var opportunity = await _context.Opportunities
                    .Include(o => o.NGO)
                    .Include(o => o.Applications)
                    .FirstOrDefaultAsync(o => o.Id == application.OpportunityId &&
                                       o.Status == OpportunityStatus.Active &&
                                       o.NGO.IsApproved);

                if (opportunity == null)
                {
                    TempData["ErrorMessage"] = "Opportunity not found or no longer available.";
                    return RedirectToAction("BrowseOpportunities");
                }

                // Check if user has already applied
                var existingApplication = await _context.Applications
                    .FirstOrDefaultAsync(a => a.OpportunityId == application.OpportunityId && a.VolunteerId == user.Id);

                if (existingApplication != null)
                {
                    TempData["ErrorMessage"] = "You have already applied for this opportunity.";
                    return RedirectToAction("OpportunityDetails", new { id = application.OpportunityId });
                }

                // Check if there are spots available
                var currentVolunteers = opportunity.Applications.Count(a => a.Status == ApplicationStatus.Approved);
                var spotsLeft = opportunity.MaxVolunteers - currentVolunteers;

                if (spotsLeft <= 0)
                {
                    TempData["ErrorMessage"] = "Sorry, this opportunity is now full.";
                    return RedirectToAction("OpportunityDetails", new { id = application.OpportunityId });
                }

                // Set required fields
                application.VolunteerId = user.Id;
                application.ApplicationDate = DateTime.UtcNow;
                application.Status = ApplicationStatus.Pending;

                // Add to database
                _context.Applications.Add(application);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Your application for '{opportunity.Title}' has been submitted successfully! The NGO will review it soon.";
                return RedirectToAction("OpportunityDetails", new { id = application.OpportunityId });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred while submitting your application: {ex.Message}";
                return RedirectToAction("OpportunityDetails", new { id = application.OpportunityId });
            }
        }


        // ===== MY APPLICATIONS =====
        public async Task<IActionResult> MyApplications()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var applications = await _context.Applications
                .Include(a => a.Opportunity)
                    .ThenInclude(o => o.NGO)
                .Where(a => a.VolunteerId == user.Id)
                .OrderByDescending(a => a.ApplicationDate)
                .ToListAsync();

            // Calculate statistics
            ViewBag.TotalApplications = applications.Count;
            ViewBag.PendingApplications = applications.Count(a => a.Status == ApplicationStatus.Pending);
            ViewBag.ApprovedApplications = applications.Count(a => a.Status == ApplicationStatus.Approved);
            ViewBag.RejectedApplications = applications.Count(a => a.Status == ApplicationStatus.Rejected);

            return View(applications);
        }

        // ===== WITHDRAW APPLICATION =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> WithdrawApplication(int applicationId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            try
            {
                var application = await _context.Applications
                    .Include(a => a.Opportunity)
                    .FirstOrDefaultAsync(a => a.Id == applicationId && a.VolunteerId == user.Id);

                if (application == null)
                {
                    TempData["ErrorMessage"] = "Application not found.";
                    return RedirectToAction("MyApplications");
                }

                if (application.Status != ApplicationStatus.Pending)
                {
                    TempData["ErrorMessage"] = "Only pending applications can be withdrawn.";
                    return RedirectToAction("MyApplications");
                }

                application.Status = ApplicationStatus.Withdrawn;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Your application for '{application.Opportunity.Title}' has been withdrawn.";
                return RedirectToAction("MyApplications");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error withdrawing application: {ex.Message}";
                return RedirectToAction("MyApplications");
            }
        }

        // ===== VIEW APPLICATION DETAILS =====
        public async Task<IActionResult> ApplicationDetails(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var application = await _context.Applications
                .Include(a => a.Opportunity)
                    .ThenInclude(o => o.NGO)
                .FirstOrDefaultAsync(a => a.Id == id && a.VolunteerId == user.Id);

            if (application == null)
            {
                TempData["ErrorMessage"] = "Application not found.";
                return RedirectToAction("MyApplications");
            }

            return View(application);
        }


        // ===== MY HOURS =====
        public async Task<IActionResult> MyHours()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var volunteerHours = await _context.VolunteerHours
                .Include(vh => vh.Application)
                    .ThenInclude(a => a.Opportunity)
                        .ThenInclude(o => o.NGO)
                .Where(vh => vh.Application.VolunteerId == user.Id)
                .OrderByDescending(vh => vh.ActivityDate)
                .ToListAsync();

            // Calculate statistics
            var totalHours = volunteerHours.Where(vh => vh.IsVerified).Sum(vh => vh.HoursLogged);
            var pendingHours = volunteerHours.Where(vh => !vh.IsVerified).Sum(vh => vh.HoursLogged);
            var totalSessions = volunteerHours.Count;
            var verifiedSessions = volunteerHours.Count(vh => vh.IsVerified);

            ViewBag.TotalHours = totalHours;
            ViewBag.PendingHours = pendingHours;
            ViewBag.TotalSessions = totalSessions;
            ViewBag.VerifiedSessions = verifiedSessions;

            // Get approved applications for logging new hours
            var approvedApplications = await _context.Applications
                .Include(a => a.Opportunity)
                    .ThenInclude(o => o.NGO)
                .Where(a => a.VolunteerId == user.Id && a.Status == ApplicationStatus.Approved)
                .ToListAsync();

            ViewBag.ApprovedApplications = approvedApplications;

            return View(volunteerHours);
        }

        // ===== LOG HOURS =====
        // ===== LOG HOURS =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LogHours(int applicationId, decimal hoursLogged, DateTime activityDate, string description = "")
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            try
            {
                // Verify the application belongs to the user and is approved
                var application = await _context.Applications
                    .Include(a => a.Opportunity)
                    .FirstOrDefaultAsync(a => a.Id == applicationId &&
                                       a.VolunteerId == user.Id &&
                                       a.Status == ApplicationStatus.Approved);

                if (application == null)
                {
                    TempData["ErrorMessage"] = "Invalid application or application not approved.";
                    return RedirectToAction("MyHours");
                }

                // Validate hours
                if (hoursLogged <= 0 || hoursLogged > 24)
                {
                    TempData["ErrorMessage"] = "Hours must be between 0.1 and 24.";
                    return RedirectToAction("MyHours");
                }

                // Validate date
                if (activityDate > DateTime.Today)
                {
                    TempData["ErrorMessage"] = "Activity date cannot be in the future.";
                    return RedirectToAction("MyHours");
                }

                if (activityDate < application.Opportunity.StartDate.Date)
                {
                    TempData["ErrorMessage"] = "Activity date cannot be before the opportunity start date.";
                    return RedirectToAction("MyHours");
                }

                // Create volunteer hour record
                var volunteerHour = new VolunteerHour
                {
                    ApplicationId = applicationId,
                    HoursLogged = hoursLogged,
                    ActivityDate = activityDate,
                    Description = description?.Trim(),
                    IsVerified = false
                };

                _context.VolunteerHours.Add(volunteerHour);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Successfully logged {hoursLogged} hours for {application.Opportunity.Title}. Awaiting NGO verification.";
                return RedirectToAction("MyHours");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error logging hours: {ex.Message}";
                return RedirectToAction("MyHours");
            }
        }

        // ===== DELETE HOUR ENTRY =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteHourEntry(int hourId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            try
            {
                var volunteerHour = await _context.VolunteerHours
                    .Include(vh => vh.Application)
                    .FirstOrDefaultAsync(vh => vh.Id == hourId && vh.Application.VolunteerId == user.Id);

                if (volunteerHour == null)
                {
                    TempData["ErrorMessage"] = "Hour entry not found.";
                    return RedirectToAction("MyHours");
                }

                if (volunteerHour.IsVerified)
                {
                    TempData["ErrorMessage"] = "Cannot delete verified hour entries.";
                    return RedirectToAction("MyHours");
                }

                _context.VolunteerHours.Remove(volunteerHour);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Hour entry deleted successfully.";
                return RedirectToAction("MyHours");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting hour entry: {ex.Message}";
                return RedirectToAction("MyHours");
            }
        }
    }
}