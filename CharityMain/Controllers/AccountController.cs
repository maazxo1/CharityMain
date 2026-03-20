using CharityMain.Data;
using CharityMain.Models.Entities;
using CharityMain.Models.ViewModels;
using CharityMain.Models.VIewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using System.Net;

namespace CharityMain.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AccountController> _logger;
        private readonly IConfiguration _configuration;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext context,
            ILogger<AccountController> logger,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _context = context;
            _logger = logger;
            _configuration = configuration;
        }

        // ===== LOGIN =====
        [HttpGet]
        public IActionResult Login()
        {
            // If user is already authenticated, redirect to their dashboard
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Admin"))
                    return RedirectToAction("Index", "Admin");
                else if (User.IsInRole("NGO"))
                    return RedirectToAction("Index", "NGO");
                else if (User.IsInRole("Volunteer"))
                    return RedirectToAction("Index", "Volunteer");
                else if (User.IsInRole("Donor"))
                    return RedirectToAction("Index", "Donor");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Sign out any existing session first
                await _signInManager.SignOutAsync();

                var result = await _signInManager.PasswordSignInAsync(
                    model.Email,
                    model.Password,
                    isPersistent: model.RememberMe,
                    lockoutOnFailure: true);

                if (result.Succeeded)
                {
                    // Find user and redirect based on role
                    var user = await _userManager.FindByEmailAsync(model.Email);
                    if (user != null)
                    {
                        var roles = await _userManager.GetRolesAsync(user);

                        // Set success message
                        TempData["SuccessMessage"] = $"Welcome back, {user.FirstName}!";

                        return RedirectBasedOnRole(roles);
                    }
                }

                if (result.IsLockedOut)
                {
                    ModelState.AddModelError(string.Empty, "Your account has been locked. Please try again later.");
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Invalid login attempt. Please check your email and password.");
                }
            }

            return View(model);
        }

        // ===== REGISTER =====
        [HttpGet]
        public IActionResult Register()
        {
            // If user is already authenticated, redirect to their dashboard
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Check if email already exists
                var existingUser = await _userManager.FindByEmailAsync(model.Email);
                if (existingUser != null)
                {
                    ModelState.AddModelError("Email", "This email is already registered.");
                    return View(model);
                }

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

        // ===== LOGOUT =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            TempData["SuccessMessage"] = "You have been logged out successfully.";
            return RedirectToAction("Login", "Account");
        }

        // ===== ACCESS DENIED =====
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // ===== FORGOT PASSWORD =====
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);

            // ✅ NEW: Check if user exists - if not, show error
            if (user == null)
            {
                ModelState.AddModelError("Email", "This email address is not registered in our system.");
                return View(model);
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebUtility.UrlEncode(token);

            var callbackUrl = Url.Action(
                "ResetPassword",
                "Account",
                new { token = encodedToken, email = model.Email },
                protocol: Request.Scheme);

            // SEND EMAIL
            try
            {
                await SendResetEmailAsync(user.Email, callbackUrl);
                _logger.LogInformation($"Password reset email sent to {user.Email}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send email to {user.Email}");
                ModelState.AddModelError(string.Empty, "Failed to send reset email. Please try again later.");
                return View(model);
            }

            TempData["SuccessMessage"] = "Password reset link has been sent to your email.";
            return RedirectToAction(nameof(ForgotPasswordConfirmation));
        }

        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        // ===== RESET PASSWORD =====
        [HttpGet]
        public IActionResult ResetPassword(string token, string email)
        {
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(email))
            {
                TempData["ErrorMessage"] = "Invalid password reset link.";
                return RedirectToAction(nameof(Login));
            }

            var model = new ResetPasswordViewModel
            {
                Token = token,
                Email = email
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                // Don't reveal that the user does not exist
                TempData["SuccessMessage"] = "Your password has been reset successfully.";
                return RedirectToAction(nameof(ResetPasswordConfirmation));
            }

            // Decode the token
            var decodedToken = WebUtility.UrlDecode(model.Token);

            var result = await _userManager.ResetPasswordAsync(user, decodedToken, model.Password);

            if (result.Succeeded)
            {
                _logger.LogInformation($"Password reset successful for user: {user.Email}");
                TempData["SuccessMessage"] = "Your password has been reset successfully. You can now login with your new password.";
                return RedirectToAction(nameof(ResetPasswordConfirmation));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult ResetPasswordConfirmation()
        {
            return View();
        }

        // ===== HELPER METHODS =====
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


        private async Task SendResetEmailAsync(string toEmail, string resetLink)
        {
            var smtpServer = _configuration["EmailSettings:SmtpServer"];
            var smtpPort = int.TryParse(_configuration["EmailSettings:SmtpPort"], out var parsedPort) ? parsedPort : 587;
            var senderEmail = _configuration["EmailSettings:SenderEmail"];
            var senderPassword = _configuration["EmailSettings:SenderPassword"];
            var senderName = _configuration["EmailSettings:SenderName"];

            var htmlBody = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 0; padding: 0; background: #f4f4f4; }}
        .container {{ max-width: 600px; margin: 20px auto; background: white; border-radius: 10px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background: linear-gradient(135deg, #007bff 0%, #0056b3 100%); color: white; padding: 40px 20px; text-align: center; }}
        .header h1 {{ margin: 0; font-size: 28px; }}
        .content {{ padding: 40px 30px; }}
        .content h2 {{ color: #333; margin-top: 0; }}
        .content p {{ color: #666; line-height: 1.6; font-size: 16px; }}
        .button {{ display: inline-block; background: #007bff; color: white; padding: 15px 40px; text-decoration: none; border-radius: 5px; font-weight: bold; margin: 20px 0; }}
        .button:hover {{ background: #0056b3; }}
        .warning {{ background: #fff3cd; border-left: 4px solid #ffc107; padding: 15px; margin: 20px 0; color: #856404; }}
        .footer {{ background: #333; color: white; padding: 20px; text-align: center; font-size: 14px; }}
        .footer p {{ margin: 5px 0; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>🔐 Password Reset Request</h1>
        </div>
        <div class='content'>
            <h2>Hello!</h2>
            <p>We received a request to reset your password for your CharityMain account.</p>
            <p>Click the button below to reset your password:</p>
            <center>
                <a href='{resetLink}' class='button'>Reset My Password</a>
            </center>
            <div class='warning'>
                <strong>⚠️ Important:</strong> This link will expire in 24 hours for security reasons.
            </div>
            <p>If you didn't request this password reset, please ignore this email.</p>
            <hr style='border: none; border-top: 1px solid #ddd; margin: 30px 0;'>
            <p style='font-size: 14px; color: #999;'>
                <strong>Button not working?</strong> Copy and paste this link:<br>
                <span style='color: #007bff; word-break: break-all;'>{resetLink}</span>
            </p>
        </div>
        <div class='footer'>
            <p><strong>CharityMain</strong></p>
            <p>Making a Difference Together</p>
            <p>© 2025 CharityMain. All rights reserved.</p>
        </div>
    </div>
</body>
</html>";

            using (var smtpClient = new System.Net.Mail.SmtpClient(smtpServer, smtpPort))
            {
                smtpClient.EnableSsl = true;
                smtpClient.UseDefaultCredentials = false;
                smtpClient.Credentials = new System.Net.NetworkCredential(senderEmail, senderPassword);

                var mailMessage = new System.Net.Mail.MailMessage
                {
                    From = new System.Net.Mail.MailAddress(senderEmail, senderName),
                    Subject = "Reset Your Password - CharityMain",
                    Body = htmlBody,
                    IsBodyHtml = true
                };
                mailMessage.To.Add(toEmail);

                await smtpClient.SendMailAsync(mailMessage);
            }
        }
    }
}