using CharityMain.Data;
using CharityMain.Models.Entities;
using CharityMain.Settings;
using iText.IO.Font.Constants;
using iText.Kernel.Colors;
using iText.Kernel.Font;
using iText.Kernel.Pdf;
using iText.Layout.Properties;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using iText.Layout;
using iText.Layout.Element;


namespace CharityMain.Controllers
{
    [Authorize(Roles = "Donor,Volunteer")]
    public class DonorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IOptions<StripeSettings> _stripeSettings;

        public DonorController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IOptions<StripeSettings> stripeSettings)
        {
            _context = context;
            _userManager = userManager;
            _stripeSettings = stripeSettings;
        }

        // ===== DASHBOARD =====
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            // Get donor statistics
            var donations = await _context.Donations
                .Include(d => d.Campaign)
                .ThenInclude(c => c.NGO)
                .Where(d => d.DonorId == user.Id)
                .ToListAsync();

            ViewBag.TotalDonations = donations.Count;
            ViewBag.TotalAmountDonated = donations.Sum(d => d.Amount);
            ViewBag.ActiveRecurring = donations.Count(d => d.IsRecurring);
            ViewBag.CampaignsSupported = donations.Select(d => d.CampaignId).Distinct().Count();

            ViewBag.RecentDonations = donations.OrderByDescending(d => d.DonatedAt).Take(5).ToList();

            var featuredCampaigns = await _context.Campaigns
                .Include(c => c.NGO)
                .Where(c => c.IsActive && c.EndDate > DateTime.Now && c.NGO.IsApproved)
                .OrderByDescending(c => c.CreatedAt)
                .Take(3)
                .ToListAsync();

            ViewBag.FeaturedCampaigns = featuredCampaigns;

            // ADD THESE LINES FOR USER NAME
            ViewBag.UserFirstName = user.FirstName;
            ViewBag.UserLastName = user.LastName;
            ViewBag.UserProfilePicture = user.ProfilePicture;

            return View();
        }

        // ===== BROWSE CAMPAIGNS =====
        public async Task<IActionResult> Campaigns(string category, string search)
        {
            var campaignsQuery = _context.Campaigns
                .Include(c => c.NGO)
                .Include(c => c.Donations)
                .Where(c => c.IsActive && c.EndDate > DateTime.Now && c.NGO.IsApproved);

            if (!string.IsNullOrEmpty(category) && category != "All")
            {
                campaignsQuery = campaignsQuery.Where(c => c.Category == category);
            }

            if (!string.IsNullOrEmpty(search))
            {
                campaignsQuery = campaignsQuery.Where(c =>
                    c.Title.Contains(search) ||
                    c.Description.Contains(search) ||
                    c.NGO.OrganizationName.Contains(search));
            }

            var campaigns = await campaignsQuery
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            ViewBag.Categories = new List<string> { "All", "Education", "Health", "Environment", "Poverty", "Animals", "Emergency" };
            ViewBag.SelectedCategory = category ?? "All";

            return View(campaigns);
        }

        // ===== CAMPAIGN DETAILS =====
        public async Task<IActionResult> CampaignDetails(int id)
        {
            var campaign = await _context.Campaigns
                .Include(c => c.NGO)
                .Include(c => c.Donations)
                .ThenInclude(d => d.Donor)
                .FirstOrDefaultAsync(c => c.Id == id && c.NGO.IsApproved);

            if (campaign == null)
            {
                TempData["ErrorMessage"] = "Campaign not found.";
                return RedirectToAction(nameof(Campaigns));
            }

            ViewBag.ProgressPercentage = campaign.GoalAmount > 0
                ? (int)((campaign.CurrentAmount / campaign.GoalAmount) * 100)
                : 0;

            ViewBag.DaysRemaining = (campaign.EndDate - DateTime.Now).Days;
            ViewBag.StripePublishableKey = _stripeSettings.Value.PublishableKey;

            return View(campaign);
        }

        // ===== DONATE WITH STRIPE =====
        [HttpPost]
        public async Task<IActionResult> MakeDonation([FromBody] DonationRequest request)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                    return Json(new { success = false, message = "User not found" });

                var campaign = await _context.Campaigns.FindAsync(request.CampaignId);
                if (campaign == null)
                    return Json(new { success = false, message = "Campaign not found" });

                if (request.Amount <= 0)
                    return Json(new { success = false, message = "Invalid donation amount" });

                var paymentIntentOptions = new PaymentIntentCreateOptions
                {
                    Amount = (long)(request.Amount * 100),
                    Currency = "usd",
                    PaymentMethod = request.PaymentMethodId,
                    Confirm = true,
                    Description = $"Donation to {campaign.Title}",
                    ReceiptEmail = user.Email,
                    Metadata = new Dictionary<string, string>
                    {
                        { "campaign_id", request.CampaignId.ToString() },
                        { "campaign_title", campaign.Title },
                        { "donor_id", user.Id },
                        { "donor_name", $"{user.FirstName} {user.LastName}" },
                        { "donor_email", user.Email }
                    },
                    AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
                    {
                        Enabled = true,
                        AllowRedirects = "never"
                    },
                    Expand = new List<string> { "latest_charge" }
                };

                var paymentIntentService = new PaymentIntentService();
                PaymentIntent paymentIntent = await paymentIntentService.CreateAsync(paymentIntentOptions);

                if (paymentIntent.Status != "succeeded")
                {
                    return Json(new
                    {
                        success = false,
                        message = "Payment was not completed. Please try again."
                    });
                }

                var donation = new Donation
                {
                    DonorId = user.Id,
                    CampaignId = request.CampaignId,
                    Amount = request.Amount,
                    Message = request.Message,
                    IsAnonymous = request.IsAnonymous,
                    IsRecurring = request.IsRecurring,
                    RecurringFrequency = request.IsRecurring ? request.RecurringFrequency : null,
                    PaymentMethod = "Stripe",
                    TransactionId = paymentIntent.Id,
                    PaymentStatus = "Completed",
                    DonatedAt = DateTime.Now,
                    ReceiptSent = false
                };

                _context.Donations.Add(donation);
                campaign.CurrentAmount += request.Amount;
                await _context.SaveChangesAsync();

                string receiptUrl = null;
                if (paymentIntent.LatestCharge != null)
                {
                    var charge = paymentIntent.LatestCharge as Charge;
                    receiptUrl = charge?.ReceiptUrl;
                }

                return Json(new
                {
                    success = true,
                    message = "Thank you for your generous donation!",
                    transactionId = paymentIntent.Id,
                    receiptUrl = receiptUrl
                });
            }
            catch (StripeException stripeEx)
            {
                return Json(new
                {
                    success = false,
                    message = $"Payment error: {stripeEx.StripeError?.Message ?? stripeEx.Message}"
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Error processing donation: " + ex.Message
                });
            }
        }

        // ===== MY DONATIONS =====
        public async Task<IActionResult> MyDonations()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var donations = await _context.Donations
                .Include(d => d.Campaign)
                .ThenInclude(c => c.NGO)
                .Where(d => d.DonorId == user.Id)
                .OrderByDescending(d => d.DonatedAt)
                .ToListAsync();

            ViewBag.TotalDonated = donations.Sum(d => d.Amount);
            ViewBag.TotalDonations = donations.Count;

            return View(donations);
        }

        // ===== DOWNLOAD RECEIPT =====
        [HttpGet]
        public async Task<IActionResult> DownloadReceipt(int id)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return RedirectToAction("Login", "Account");

                var donation = await _context.Donations
                    .Include(d => d.Campaign)
                    .ThenInclude(c => c.NGO)
                    .FirstOrDefaultAsync(d => d.Id == id && d.DonorId == user.Id);

                if (donation == null)
                {
                    TempData["ErrorMessage"] = "Donation not found.";
                    return RedirectToAction(nameof(MyDonations));
                }

                if (!string.IsNullOrEmpty(donation.TransactionId) && donation.TransactionId.StartsWith("pi_"))
                {
                    try
                    {
                        var paymentIntentService = new PaymentIntentService();
                        var options = new PaymentIntentGetOptions
                        {
                            Expand = new List<string> { "latest_charge" }
                        };

                        var paymentIntent = await paymentIntentService.GetAsync(donation.TransactionId, options);

                        if (paymentIntent.LatestCharge != null)
                        {
                            var charge = paymentIntent.LatestCharge as Charge;
                            var receiptUrl = charge?.ReceiptUrl;

                            if (!string.IsNullOrEmpty(receiptUrl))
                            {
                                return Redirect(receiptUrl);
                            }
                        }
                    }
                    catch (StripeException)
                    {
                        // Continue to JSON response
                    }
                }

                return Json(new
                {
                    success = true,
                    donation = new
                    {
                        amount = donation.Amount,
                        date = donation.DonatedAt.ToString("MMMM dd, yyyy"),
                        campaign = donation.Campaign.Title,
                        ngo = donation.Campaign.NGO.OrganizationName,
                        transactionId = donation.TransactionId
                    }
                });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error retrieving receipt: " + ex.Message;
                return RedirectToAction(nameof(MyDonations));
            }
        }

        // ===== IMPACT REPORT =====
        public async Task<IActionResult> ImpactReport()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var donations = await _context.Donations
                .Include(d => d.Campaign)
                .ThenInclude(c => c.NGO)
                .Where(d => d.DonorId == user.Id)
                .ToListAsync();

            ViewBag.TotalDonated = donations.Sum(d => d.Amount);
            ViewBag.TotalDonations = donations.Count;
            ViewBag.CampaignsSupported = donations.Select(d => d.CampaignId).Distinct().Count();
            ViewBag.NGOsHelped = donations.Select(d => d.Campaign.NGOId).Distinct().Count();
            ViewBag.Donations = donations;

            return View();
        }


        // ===== DOWNLOAD IMPACT REPORT PDF =====
        [HttpGet]
        public async Task<IActionResult> DownloadImpactReportPDF()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var donations = await _context.Donations
                .Include(d => d.Campaign)
                .ThenInclude(c => c.NGO)
                .Where(d => d.DonorId == user.Id)
                .OrderByDescending(d => d.DonatedAt)
                .ToListAsync();

            var totalDonated = donations.Sum(d => d.Amount);
            var totalDonations = donations.Count;
            var campaignsSupported = donations.Select(d => d.CampaignId).Distinct().Count();
            var ngosHelped = donations.Select(d => d.Campaign.NGOId).Distinct().Count();

            using (var memoryStream = new MemoryStream())
            {
                var writer = new PdfWriter(memoryStream);
                var pdf = new PdfDocument(writer);
                var document = new Document(pdf);

                // Create fonts
                var boldFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
                var normalFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

                // Title
                document.Add(new Paragraph("Impact Report")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(boldFont)
                    .SetFontSize(24)
                    .SetMarginBottom(10));

                document.Add(new Paragraph($"{user.FirstName} {user.LastName}")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(normalFont)
                    .SetFontSize(14)
                    .SetMarginBottom(5));

                document.Add(new Paragraph($"Generated: {DateTime.Now:MMMM dd, yyyy}")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(normalFont)
                    .SetFontSize(12)
                    .SetMarginBottom(30));

                // Summary Statistics Section
                document.Add(new Paragraph("Your Giving Summary")
                    .SetFont(boldFont)
                    .SetFontSize(16)
                    .SetMarginBottom(15));

                var statsTable = new Table(4);
                statsTable.SetWidth(UnitValue.CreatePercentValue(100));

                // Headers
                statsTable.AddHeaderCell(new Cell().Add(new Paragraph("Total Donated").SetFont(boldFont))
                    .SetBackgroundColor(new DeviceRgb(37, 99, 235))
                    .SetFontColor(ColorConstants.WHITE));
                statsTable.AddHeaderCell(new Cell().Add(new Paragraph("Total Donations").SetFont(boldFont))
                    .SetBackgroundColor(new DeviceRgb(16, 185, 129))
                    .SetFontColor(ColorConstants.WHITE));
                statsTable.AddHeaderCell(new Cell().Add(new Paragraph("Campaigns Supported").SetFont(boldFont))
                    .SetBackgroundColor(new DeviceRgb(139, 92, 246))
                    .SetFontColor(ColorConstants.WHITE));
                statsTable.AddHeaderCell(new Cell().Add(new Paragraph("NGOs Helped").SetFont(boldFont))
                    .SetBackgroundColor(new DeviceRgb(245, 158, 11))
                    .SetFontColor(ColorConstants.WHITE));

                // Data
                statsTable.AddCell($"${totalDonated:N2}");
                statsTable.AddCell(totalDonations.ToString());
                statsTable.AddCell(campaignsSupported.ToString());
                statsTable.AddCell(ngosHelped.ToString());

                document.Add(statsTable);
                document.Add(new Paragraph("\n"));

                // Category Breakdown
                var categoryGroups = donations
                    .GroupBy(d => d.Campaign.Category)
                    .Select(g => new { Category = g.Key, Amount = g.Sum(d => d.Amount) })
                    .OrderByDescending(x => x.Amount)
                    .ToList();

                if (categoryGroups.Any())
                {
                    document.Add(new Paragraph("Donations by Category")
                        .SetFont(boldFont)
                        .SetFontSize(16)
                        .SetMarginBottom(15));

                    var categoryTable = new Table(2);
                    categoryTable.SetWidth(UnitValue.CreatePercentValue(100));

                    categoryTable.AddHeaderCell(new Cell().Add(new Paragraph("Category").SetFont(boldFont))
                        .SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                    categoryTable.AddHeaderCell(new Cell().Add(new Paragraph("Amount").SetFont(boldFont))
                        .SetBackgroundColor(ColorConstants.LIGHT_GRAY));

                    foreach (var cat in categoryGroups)
                    {
                        categoryTable.AddCell(cat.Category ?? "Other");
                        categoryTable.AddCell($"${cat.Amount:N2}");
                    }

                    document.Add(categoryTable);
                    document.Add(new Paragraph("\n"));
                }

                // Donation History
                document.Add(new Paragraph("Recent Donation History")
                    .SetFont(boldFont)
                    .SetFontSize(16)
                    .SetMarginBottom(15));

                var donationTable = new Table(5);
                donationTable.SetWidth(UnitValue.CreatePercentValue(100));

                // Headers
                donationTable.AddHeaderCell(new Cell().Add(new Paragraph("Date").SetFont(boldFont))
                    .SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                donationTable.AddHeaderCell(new Cell().Add(new Paragraph("Campaign").SetFont(boldFont))
                    .SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                donationTable.AddHeaderCell(new Cell().Add(new Paragraph("NGO").SetFont(boldFont))
                    .SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                donationTable.AddHeaderCell(new Cell().Add(new Paragraph("Category").SetFont(boldFont))
                    .SetBackgroundColor(ColorConstants.LIGHT_GRAY));
                donationTable.AddHeaderCell(new Cell().Add(new Paragraph("Amount").SetFont(boldFont))
                    .SetBackgroundColor(ColorConstants.LIGHT_GRAY));

                // Data (showing last 20 donations)
                foreach (var donation in donations.Take(20))
                {
                    donationTable.AddCell(donation.DonatedAt.ToString("MMM dd, yyyy"));
                    donationTable.AddCell(donation.Campaign.Title ?? "N/A");
                    donationTable.AddCell(donation.Campaign.NGO.OrganizationName ?? "N/A");
                    donationTable.AddCell(donation.Campaign.Category ?? "N/A");
                    donationTable.AddCell($"${donation.Amount:N2}");
                }

                document.Add(donationTable);

                // Footer
                document.Add(new Paragraph("\n\nThank you for your generosity!")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFont(boldFont)
                    .SetFontSize(14)
                    .SetFontColor(new DeviceRgb(16, 185, 129)));

                document.Close();

                return File(memoryStream.ToArray(), "application/pdf",
                    $"Impact_Report_{user.FirstName}_{DateTime.Now:yyyyMMdd}.pdf");
            }
        }

        // ===== PROFILE =====
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var donations = await _context.Donations
                .Include(d => d.Campaign)
                .Where(d => d.DonorId == user.Id)
                .ToListAsync();

            ViewBag.TotalDonated = donations.Sum(d => d.Amount);
            ViewBag.TotalDonations = donations.Count;
            ViewBag.MemberSince = user.CreatedAt;
            ViewBag.RecurringDonations = donations.Count(d => d.IsRecurring);

            return View(user);
        }

        [HttpPost]
        public async Task<IActionResult> UpdatePersonalInfo(string firstName, string lastName, string bio)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                user.FirstName = firstName;
                user.LastName = lastName;
                user.Bio = bio;

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Profile updated successfully" });
                }

                return Json(new { success = false, message = "Failed to update profile" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateContactInfo(string phoneNumber, string address, string city, string postalCode, string country)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                user.PhoneNumber = phoneNumber;
                user.Address = address;
                user.City = city;
                user.PostalCode = postalCode;
                user.Country = country;

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Contact information updated" });
                }

                return Json(new { success = false, message = "Failed to update contact info" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdatePreferences(bool emailNotifications, bool campaignUpdates, bool monthlyReport, bool recommendations)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                user.EmailNotificationsEnabled = emailNotifications;

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Preferences saved" });
                }

                return Json(new { success = false, message = "Failed to save preferences" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdatePrivacy(bool isProfilePublic, bool showNameOnDonations, bool showDonationAmounts)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                user.IsProfilePublic = isProfilePublic;

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Privacy settings updated" });
                }

                return Json(new { success = false, message = "Failed to update privacy" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);

                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Password changed successfully" });
                }

                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                return Json(new { success = false, message = errors });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UploadProfileImage(IFormFile profileImage)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                if (profileImage != null && profileImage.Length > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                    var extension = Path.GetExtension(profileImage.FileName).ToLowerInvariant();

                    if (!allowedExtensions.Contains(extension))
                    {
                        return Json(new { success = false, message = "Invalid file type. Only JPG, PNG, and GIF are allowed." });
                    }

                    if (profileImage.Length > 5 * 1024 * 1024)
                    {
                        return Json(new { success = false, message = "File size must be less than 5MB" });
                    }

                    using (var memoryStream = new MemoryStream())
                    {
                        await profileImage.CopyToAsync(memoryStream);
                        var imageBytes = memoryStream.ToArray();
                        var base64String = Convert.ToBase64String(imageBytes);
                        user.ProfilePicture = $"data:image/{extension.Replace(".", "")};base64,{base64String}";
                    }

                    var result = await _userManager.UpdateAsync(user);

                    if (result.Succeeded)
                    {
                        return Json(new { success = true, message = "Profile image updated", imageUrl = user.ProfilePicture });
                    }
                }

                return Json(new { success = false, message = "No file uploaded" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ===== CHART DATA APIs =====
        [HttpGet]
        public async Task<IActionResult> GetDonationTrends()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            var donations = await _context.Donations
                .Where(d => d.DonorId == user.Id)
                .ToListAsync();

            var last6Months = Enumerable.Range(0, 6)
                .Select(i => DateTime.Now.AddMonths(-i))
                .OrderBy(d => d)
                .ToList();

            var monthlyData = last6Months.Select(month => new
            {
                month = month.ToString("MMM yyyy"),
                amount = donations
                    .Where(d => d.DonatedAt.Year == month.Year && d.DonatedAt.Month == month.Month)
                    .Sum(d => d.Amount)
            }).ToList();

            return Json(new { success = true, data = monthlyData });
        }

        [HttpGet]
        public async Task<IActionResult> GetCategoryDistribution()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            var donations = await _context.Donations
                .Include(d => d.Campaign)
                .Where(d => d.DonorId == user.Id)
                .ToListAsync();

            var categoryData = donations
                .GroupBy(d => d.Campaign.Category)
                .Select(g => new { category = g.Key, amount = g.Sum(d => d.Amount) })
                .ToList();

            return Json(new { success = true, data = categoryData });
        }
    }

    public class DonationRequest
    {
        public int CampaignId { get; set; }
        public decimal Amount { get; set; }
        public string Message { get; set; }
        public bool IsAnonymous { get; set; }
        public bool IsRecurring { get; set; }
        public string RecurringFrequency { get; set; }
        public string PaymentMethodId { get; set; }
    }
}