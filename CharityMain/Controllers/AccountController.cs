using CharityMain.Data;
using CharityMain.Models.Entities;
using CharityMain.Models.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CharityMain.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;


        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _context = context;
        }

        // GET: Login
        public IActionResult Login()
        {
            return View();
        }

        // POST: Login
        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var result = await _signInManager.PasswordSignInAsync(
                    model.Email,
                    model.Password,
                    model.RememberMe,
                    lockoutOnFailure: false);

                if (result.Succeeded)
                {
                    // Find user and redirect based on role
                    var user = await _userManager.FindByEmailAsync(model.Email);
                    if (user != null)
                    {
                        var roles = await _userManager.GetRolesAsync(user);
                        return RedirectBasedOnRole(roles);
                    }
                }

                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            }

            return View(model);
        }

        // GET: Register
        public IActionResult Register()
        {
            return View();
        }

        // POST: Register
        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    // Assign role to user
                    await _userManager.AddToRoleAsync(user, model.Role);

                    // Add to summary table for easy viewing
                    var summaryEntry = new UserRolesSummary
                    {
                        UserId = user.Id,
                        UserEmail = user.Email,
                        UserName = $"{user.FirstName} {user.LastName}",
                        RoleName = model.Role,
                        CreatedAt = user.CreatedAt
                    };

                    _context.UserRolesSummary.Add(summaryEntry);
                    await _context.SaveChangesAsync();

                    // Set success message
                    TempData["SuccessMessage"] = $"Account created successfully! Welcome {user.FirstName}, you can now log in.";

                    return RedirectToAction("Login", "Account");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        // POST: Logout
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }

        private IActionResult RedirectBasedOnRole(IList<string> roles)
        {
            if (roles.Contains(UserRoles.Admin))
                return RedirectToAction("Index", "Admin");
            else if (roles.Contains(UserRoles.NGO))
                return RedirectToAction("Index", "NGO");
            else if (roles.Contains(UserRoles.Volunteer))
                return RedirectToAction("Index", "Volunteer");
            else if (roles.Contains(UserRoles.Donor))
                return RedirectToAction("Index", "Donor");
            else
                return RedirectToAction("Index", "Home");
        }
    }
}