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

        // Landing Page
        public async Task<IActionResult> Index()
        {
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
    }
}