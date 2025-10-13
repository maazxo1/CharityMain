using CharityMain.Data;
using CharityMain.Models;
using CharityMain.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace CharityMain.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        // Landing Page - UPDATED TO CHECK AUTHENTICATION FIRST
        public async Task<IActionResult> Index()
        {
            // CRITICAL: Check if user is authenticated FIRST
            if (User.Identity?.IsAuthenticated == true)
            {
                // Redirect authenticated users to their dashboard based on role
                if (User.IsInRole("Admin"))
                    return RedirectToAction("Index", "Admin");
                else if (User.IsInRole("NGO"))
                    return RedirectToAction("Index", "NGO");
                else if (User.IsInRole("Volunteer"))
                    return RedirectToAction("Index", "Volunteer");
                else if (User.IsInRole("Donor"))
                    return RedirectToAction("Index", "Donor");
            }

            // For non-authenticated users, show the landing page
            // Get statistics for the landing page
            ViewBag.TotalNGOs = await _context.NGOs.Where(n => n.IsApproved).CountAsync();
            ViewBag.TotalVolunteers = await _context.Users.CountAsync(u => u.Applications.Any());
            ViewBag.TotalOpportunities = await _context.Opportunities.CountAsync(o => o.Status == OpportunityStatus.Active);
            ViewBag.TotalHours = await _context.VolunteerHours.Where(vh => vh.IsVerified).SumAsync(vh => (decimal?)vh.HoursLogged) ?? 0;

            return View();
        }

        // About Page - UPDATED TO INCLUDE STATISTICS
        public async Task<IActionResult> About()
        {
            // Get statistics for the About page
            ViewBag.TotalNGOs = await _context.NGOs.Where(n => n.IsApproved).CountAsync();
            ViewBag.TotalVolunteers = await _context.Users.CountAsync(u => u.Applications.Any());
            ViewBag.TotalOpportunities = await _context.Opportunities.CountAsync(o => o.Status == OpportunityStatus.Active);
            ViewBag.TotalHours = await _context.VolunteerHours.Where(vh => vh.IsVerified).SumAsync(vh => (decimal?)vh.HoursLogged) ?? 0;

            return View();
        }

        // Contact Page
        public IActionResult Contact()
        {
            return View();
        }

        // How It Works Page
        public IActionResult HowItWorks()
        {
            return View();
        }

        // Privacy Page
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        // TEST PAGE - Keep for debugging authentication
        public IActionResult TestAuth()
        {
            ViewBag.IsAuthenticated = User.Identity?.IsAuthenticated ?? false;
            ViewBag.UserName = User.Identity?.Name ?? "Not logged in";
            ViewBag.AuthType = User.Identity?.AuthenticationType ?? "None";

            var claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList();
            ViewBag.Claims = claims;

            return View();
        }
    }
}