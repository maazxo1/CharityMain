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
        private readonly CharityMain.Services.CertificateService _certificateService;

        public VolunteerController(ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            CharityMain.Services.CertificateService certificateService)
        {
            _context = context;
            _userManager = userManager;
            _certificateService = certificateService;
        }

        // ===== VOLUNTEER DASHBOARD =====
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var userId = user.Id;

            // Get basic statistics for the dashboard
            var totalApplications = await _context.Applications
                .CountAsync(a => a.VolunteerId == userId);

            var approvedApplications = await _context.Applications
                .CountAsync(a => a.VolunteerId == userId && a.Status == ApplicationStatus.Approved);

            var pendingApplications = await _context.Applications
                .CountAsync(a => a.VolunteerId == userId && a.Status == ApplicationStatus.Pending);

            // FIX: Count completed opportunities correctly - approved apps where opportunity has ended
            var completedOpportunities = await _context.Applications
                .Include(a => a.Opportunity)
                .CountAsync(a => a.VolunteerId == userId &&
                           a.Status == ApplicationStatus.Approved &&
                           a.Opportunity.EndDate < DateTime.Now);

            // Calculate total verified hours
            var totalHoursLogged = await _context.VolunteerHours
                .Where(vh => vh.Application.VolunteerId == userId && vh.IsVerified)
                .SumAsync(vh => (decimal?)vh.HoursLogged) ?? 0;

            // Get recent applications (Recent Activity)
            var recentActivity = await _context.Applications
                .Include(a => a.Opportunity)
                    .ThenInclude(o => o.NGO)
                .Where(a => a.VolunteerId == userId)
                .OrderByDescending(a => a.ApplicationDate)
                .Take(5)
                .ToListAsync();

            // FIX: Get upcoming opportunities - approved applications with future start dates AND active status
            // FIX: Get upcoming opportunities - approved applications that are active or starting soon
            var upcomingOpportunities = await _context.Applications
                .Include(a => a.Opportunity)
                    .ThenInclude(o => o.NGO)
                .Where(a => a.VolunteerId == userId &&
                       a.Status == ApplicationStatus.Approved &&
                       a.Opportunity.EndDate > DateTime.Now) // Changed: Check EndDate instead of StartDate
                .OrderBy(a => a.Opportunity.StartDate)
                .Take(3)
                .Select(a => a.Opportunity)
                .ToListAsync();

            // Get featured campaigns for volunteers to explore
            var featuredCampaigns = await _context.Campaigns
                .Include(c => c.NGO)
                .Include(c => c.Donations)
                .Where(c => c.IsActive &&
                           c.EndDate > DateTime.Now &&
                           c.NGO.IsApproved)
                .OrderByDescending(c => c.CreatedAt)
                .Take(3)
                .ToListAsync();

            // Calculate impact score
            var impactScore = CalculateImpactScore(totalHoursLogged, approvedApplications);

            // Pass data to view
            ViewBag.User = user;
            ViewBag.VolunteerName = $"{user.FirstName} {user.LastName}";
            ViewBag.TotalApplications = totalApplications;
            ViewBag.ApprovedApplications = approvedApplications;
            ViewBag.PendingApplications = pendingApplications;
            ViewBag.CompletedOpportunities = completedOpportunities;
            ViewBag.TotalHours = totalHoursLogged;
            ViewBag.ImpactScore = impactScore;
            ViewBag.RecentActivity = recentActivity;
            ViewBag.UpcomingOpportunities = upcomingOpportunities;
            ViewBag.FeaturedCampaigns = featuredCampaigns;
            ViewBag.MemberSince = user.CreatedAt.ToString("MMMM yyyy");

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
                           o.EndDate > DateTime.Now)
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

            // Get unique categories and locations for filter dropdowns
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

        // ===== BROWSE CAMPAIGNS =====
        public async Task<IActionResult> BrowseCampaigns(string search = "", string category = "")
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            // Get all active campaigns from approved NGOs
            var campaignsQuery = _context.Campaigns
                .Include(c => c.NGO)
                .Include(c => c.Donations)
                .Where(c => c.IsActive &&
                           c.EndDate > DateTime.Now &&
                           c.NGO.IsApproved)
                .AsQueryable();

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                campaignsQuery = campaignsQuery.Where(c =>
                    c.Title.Contains(search) ||
                    c.Description.Contains(search) ||
                    c.NGO.OrganizationName.Contains(search));
            }

            // Apply category filter
            if (!string.IsNullOrEmpty(category))
            {
                campaignsQuery = campaignsQuery.Where(c => c.Category == category);
            }

            var campaigns = await campaignsQuery
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            // Get unique categories for filter dropdown
            ViewBag.Categories = await _context.Campaigns
                .Where(c => c.IsActive &&
                           c.NGO.IsApproved &&
                           !string.IsNullOrEmpty(c.Category))
                .Select(c => c.Category)
                .Distinct()
                .ToListAsync() ?? new List<string>();

            // Pass current filter values
            ViewBag.CurrentSearch = search ?? "";
            ViewBag.CurrentCategory = category ?? "";
            ViewBag.TotalCampaigns = campaigns.Count;

            return View(campaigns);
        }

        // ===== OPPORTUNITY DETAILS =====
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

        // Add this method to your VolunteerController.cs

       

        // ===== APPLY FORM =====
        public async Task<IActionResult> ApplyForm(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var opportunity = await _context.Opportunities
                .Include(o => o.NGO)
                .Include(o => o.Applications)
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

            if (existingApplication != null)
            {
                // Allow reapplication only if previous application was rejected
                if (existingApplication.Status == ApplicationStatus.Rejected)
                {
                    TempData["InfoMessage"] = "Your previous application was rejected. You can submit a new application.";
                }
                else if (existingApplication.Status == ApplicationStatus.Approved)
                {
                    TempData["ErrorMessage"] = "You have already been approved for this opportunity.";
                    return RedirectToAction("OpportunityDetails", new { id });
                }
                else if (existingApplication.Status == ApplicationStatus.Pending)
                {
                    TempData["ErrorMessage"] = "You already have a pending application for this opportunity.";
                    return RedirectToAction("OpportunityDetails", new { id });
                }
            }

            // Check if spots available
            var currentVolunteers = opportunity.Applications?.Count(a => a.Status == ApplicationStatus.Approved) ?? 0;
            var spotsLeft = opportunity.MaxVolunteers - currentVolunteers;

            if (spotsLeft <= 0)
            {
                TempData["ErrorMessage"] = "Sorry, this opportunity is now full.";
                return RedirectToAction("OpportunityDetails", new { id });
            }

            return View(opportunity);
        }

        // ===== APPLY FOR OPPORTUNITY =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyForOpportunity(Application application)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            try
            {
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

                // Check if user has an existing application
                var existingApplication = await _context.Applications
                    .FirstOrDefaultAsync(a => a.OpportunityId == application.OpportunityId && a.VolunteerId == user.Id);

                if (existingApplication != null)
                {
                    // If rejected, delete the old application and allow new one
                    if (existingApplication.Status == ApplicationStatus.Rejected)
                    {
                        _context.Applications.Remove(existingApplication);
                        await _context.SaveChangesAsync();
                    }
                    // If approved or pending, don't allow reapplication
                    else if (existingApplication.Status == ApplicationStatus.Approved)
                    {
                        TempData["ErrorMessage"] = "You have already been approved for this opportunity.";
                        return RedirectToAction("OpportunityDetails", new { id = application.OpportunityId });
                    }
                    else if (existingApplication.Status == ApplicationStatus.Pending)
                    {
                        TempData["ErrorMessage"] = "You already have a pending application for this opportunity.";
                        return RedirectToAction("OpportunityDetails", new { id = application.OpportunityId });
                    }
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
                return RedirectToAction("MyApplications");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "An error occurred while submitting your application. Please try again.";
                return RedirectToAction("ApplyForm", new { id = application.OpportunityId });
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

        // ===== APPLICATION DETAILS =====
        public async Task<IActionResult> ApplicationDetails(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            try
            {
                // Get application with all related data including NGO details
                var application = await _context.Applications
                    .Include(a => a.Opportunity)
                        .ThenInclude(o => o.NGO)
                    .Include(a => a.Volunteer) // Include volunteer details
                    .FirstOrDefaultAsync(a => a.Id == id && a.VolunteerId == user.Id);

                if (application == null)
                {
                    TempData["ErrorMessage"] = "Application not found or you don't have access to view it.";
                    return RedirectToAction("MyApplications");
                }

                return View(application);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error loading application details: {ex.Message}";
                return RedirectToAction("MyApplications");
            }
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
                .Include(a => a.VolunteerHours)
                .Where(a => a.VolunteerId == user.Id && a.Status == ApplicationStatus.Approved)
                .ToListAsync();

            ViewBag.ApprovedApplications = approvedApplications;

            return View(volunteerHours);
        }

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

                if (activityDate > application.Opportunity.EndDate.Date)
                {
                    TempData["ErrorMessage"] = "Activity date cannot be after the opportunity end date.";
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

        // ===== VOLUNTEER PROFILE =====
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            // Get volunteer statistics
            var totalApplications = await _context.Applications
                .CountAsync(a => a.VolunteerId == user.Id);

            var approvedApplications = await _context.Applications
                .CountAsync(a => a.VolunteerId == user.Id && a.Status == ApplicationStatus.Approved);

            var totalHours = await _context.VolunteerHours
                .Where(vh => vh.Application.VolunteerId == user.Id && vh.IsVerified)
                .SumAsync(vh => (decimal?)vh.HoursLogged) ?? 0;

            var impactScore = CalculateImpactScore(totalHours, approvedApplications);

            ViewBag.TotalApplications = totalApplications;
            ViewBag.ApprovedApplications = approvedApplications;
            ViewBag.TotalHours = totalHours;
            ViewBag.ImpactScore = impactScore;
            ViewBag.MemberSince = user.CreatedAt.ToString("MMMM yyyy");

            return View(user);
        }

        // ===== UPDATE PROFILE =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(string firstName, string lastName,
            string phoneNumber, string address, string city, string country,
            string skills, string interests, string bio, string profilePicture)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            try
            {
                user.FirstName = firstName?.Trim() ?? "";
                user.LastName = lastName?.Trim() ?? "";
                user.PhoneNumber = phoneNumber?.Trim();
                user.Address = address?.Trim();
                user.City = city?.Trim();
                user.Country = country?.Trim();
                user.Skills = skills?.Trim();
                user.Interests = interests?.Trim();
                user.Bio = bio?.Trim();

                // Update profile picture if provided
                if (!string.IsNullOrWhiteSpace(profilePicture))
                {
                    user.ProfilePicture = profilePicture;
                }

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "Profile updated successfully!";
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to update profile. Please try again.";
                }

                return RedirectToAction("Profile");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error updating profile: {ex.Message}";
                return RedirectToAction("Profile");
            }
        }

        // ===== HELPER METHOD =====
        private int CalculateImpactScore(decimal totalHours, int approvedApplications)
        {
            // Formula: (hours * 2) + (approved apps * 10), capped at 1000
            var score = (int)((totalHours * 2) + (approvedApplications * 10));
            return Math.Min(score, 1000);
        }

        // ===== GENERATE CERTIFICATE =====
        public async Task<IActionResult> GenerateCertificate(int applicationId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            try
            {
                var application = await _context.Applications
                    .Include(a => a.Opportunity)
                        .ThenInclude(o => o.NGO)
                    .Include(a => a.VolunteerHours)
                    .FirstOrDefaultAsync(a => a.Id == applicationId &&
                                       a.VolunteerId == user.Id &&
                                       a.Status == ApplicationStatus.Approved);

                if (application == null)
                {
                    TempData["ErrorMessage"] = "Application not found or not eligible for certificate.";
                    return RedirectToAction("MyApplications");
                }

                // Calculate total verified hours
                var totalHours = application.VolunteerHours
                    .Where(vh => vh.IsVerified)
                    .Sum(vh => vh.HoursLogged);

                if (totalHours == 0)
                {
                    TempData["ErrorMessage"] = "No verified hours found. Complete and verify hours first.";
                    return RedirectToAction("MyHours");
                }

                // Generate certificate
                var certificatePdf = _certificateService.GenerateVolunteerCertificate(
                    volunteerName: $"{user.FirstName} {user.LastName}",
                    organizationName: application.Opportunity.NGO.OrganizationName,
                    hoursCompleted: totalHours,
                    opportunityTitle: application.Opportunity.Title,
                    completionDate: DateTime.Now
                );

                // Return as downloadable PDF
                return File(certificatePdf, "application/pdf",
                    $"Certificate_{user.LastName}_{DateTime.Now:yyyyMMdd}.pdf");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error generating certificate: {ex.Message}";
                return RedirectToAction("MyApplications");
            }
        }
    }
}