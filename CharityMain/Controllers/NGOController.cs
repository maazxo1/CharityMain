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

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            var ngo = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);

            if (ngo == null)
            {
                // NGO hasn't completed profile setup yet
                return RedirectToAction("CreateProfile");
            }

            // Pass NGO info to dashboard
            return View(ngo);
        }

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

            ViewBag.Debug = $"POST method called. OrganizationName: {model.OrganizationName}";

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                ViewBag.Debug += " | ERROR: User is NULL";
                return View(model);
            }

            ViewBag.Debug += $" | User found: {user.Email}";

            if (ModelState.IsValid)
            {
                ViewBag.Debug += " | ModelState is VALID";

                // Check if NGO profile already exists
                var existingNGO = await _context.NGOs.FirstOrDefaultAsync(n => n.UserId == user.Id);
                if (existingNGO != null)
                {
                    ViewBag.Debug += " | ERROR: NGO already exists";
                    TempData["ErrorMessage"] = "NGO profile already exists.";
                    return RedirectToAction("Index");
                }

                ViewBag.Debug += " | Creating new NGO...";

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
                        CreatedAt = DateTime.UtcNow
                    };

                    _context.NGOs.Add(ngo);
                    ViewBag.Debug += " | Added to context";

                    await _context.SaveChangesAsync();
                    ViewBag.Debug += " | SAVED SUCCESSFULLY";

                    TempData["SuccessMessage"] = "Profile submitted successfully! Your organization will be reviewed and approved by our admin team.";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ViewBag.Debug += $" | SAVE ERROR: {ex.Message}";
                    if (ex.InnerException != null)
                    {
                        ViewBag.Debug += $" | Inner Exception: {ex.InnerException.Message}";
                    }
                }
            }
            else
            {
                ViewBag.Debug += " | ModelState is INVALID - Errors: ";
                foreach (var modelError in ModelState)
                {
                    foreach (var error in modelError.Value.Errors)
                    {
                        ViewBag.Debug += $" | {modelError.Key}: {error.ErrorMessage}";
                    }
                }
            }

            return View(model);
        }


    }
}