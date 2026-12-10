
using FixTrack.Data;
using FixTrack.Data.Seed;
using FixTrack.Models;
using FixTrack.ViewModels;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FixTrack.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        // ==========================================
        // REGISTRATION
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var currentUser = await _userManager.GetUserAsync(User);

                if (currentUser != null)
                    return await RedirectToRoleDashboardAsync(currentUser);
            }

            var model = new RegisterViewModel
            {
                PurokZones = await GetPurokZonesAsync()
            };

            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterViewModel model)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var currentUser = await _userManager.GetUserAsync(User);

                if (currentUser != null)
                    return await RedirectToRoleDashboardAsync(currentUser);
            }

            // ==========================================
            // VALIDATE PUROK / ZONE
            // ==========================================

            // Purok/Zone is optional.
            // Validate it only when the resident selects one.

            if (model.PurokZoneId.HasValue)
            {
                bool zoneExists = await _context.PurokZones
                    .AnyAsync(z =>
                        z.Id == model.PurokZoneId.Value &&
                        z.IsActive);

                if (!zoneExists)
                {
                    ModelState.AddModelError(
                        nameof(model.PurokZoneId),
                        "Please select a valid Purok/Zone.");
                }
            }

            // ==========================================
            // VALIDATE MODEL
            // ==========================================

            if (!ModelState.IsValid)
            {
                model.PurokZones = await GetPurokZonesAsync();
                return View(model);
            }

            // ==========================================
            // CREATE RESIDENT ACCOUNT
            // ==========================================

            var normalizedMiddleInitial =
                string.IsNullOrWhiteSpace(model.MiddleInitial)
                    ? null
                    : model.MiddleInitial.Trim().TrimEnd('.') + ".";

            var user = new ApplicationUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),

                FirstName = model.FirstName.Trim(),
                MiddleInitial = normalizedMiddleInitial,
                LastName = model.LastName.Trim(),

                ContactNumber = string.IsNullOrWhiteSpace(
                    model.ContactNumber)
                    ? null
                    : model.ContactNumber.Trim(),

                PurokZoneId = model.PurokZoneId,

                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // ==========================================
            // SAVE USER TO DATABASE
            // ==========================================

            var result = await _userManager.CreateAsync(
                user,
                model.Password);

            if (result.Succeeded)
            {
                // ==========================================
                // ASSIGN RESIDENT ROLE
                // ==========================================

                // Public registration is exclusively for residents.
                // Users cannot select their own role.

                var roleResult = await _userManager.AddToRoleAsync(
                    user,
                    FixTrackRoles.Resident);

                if (!roleResult.Succeeded)
                {
                    // Remove the newly created account if role
                    // assignment fails.

                    await _userManager.DeleteAsync(user);

                    foreach (var error in roleResult.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description);
                    }

                    model.PurokZones = await GetPurokZonesAsync();

                    return View(model);
                }

                // ==========================================
                // AUTOMATIC LOGIN
                // ==========================================

                await _signInManager.SignInAsync(
                    user,
                    isPersistent: false);

                TempData["SuccessMessage"] =
                    "Your FixTrack account has been created successfully.";

                return RedirectToAction("Index", "Resident");
            }

            // ==========================================
            // DISPLAY IDENTITY ERRORS
            // ==========================================

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            model.PurokZones = await GetPurokZonesAsync();

            return View(model);
        }

        // ==========================================
        // LOGIN
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var currentUser = await _userManager.GetUserAsync(User);

                if (currentUser != null)
                    return await RedirectToRoleDashboardAsync(currentUser);
            }

            return View(new LoginViewModel
            {
                ReturnUrl = returnUrl
            });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var currentUser = await _userManager.GetUserAsync(User);

                if (currentUser != null)
                    return await RedirectToRoleDashboardAsync(currentUser);
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(
                model.Email.Trim());

            // Prevent inactive accounts from signing in.

            if (user == null || !user.IsActive)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid login attempt or inactive account.");

                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user.UserName!,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                // Prevent open redirect vulnerabilities.

                if (!string.IsNullOrWhiteSpace(model.ReturnUrl) &&
                    Url.IsLocalUrl(model.ReturnUrl))
                {
                    return LocalRedirect(model.ReturnUrl);
                }

                return await RedirectToRoleDashboardAsync(user);
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Your account is temporarily locked. Please try again later.");
            }
            else
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid login attempt.");
            }

            return View(model);
        }

        // ==========================================
        // ROLE-BASED DASHBOARD REDIRECTION
        // ==========================================

        private async Task<IActionResult> RedirectToRoleDashboardAsync(
            ApplicationUser user)
        {
            if (await _userManager.IsInRoleAsync(
                user, FixTrackRoles.Admin))
            {
                return RedirectToAction("Index", "Admin");
            }

            if (await _userManager.IsInRoleAsync(
                user, FixTrackRoles.Official))
            {
                return RedirectToAction("Index", "Official");
            }

            if (await _userManager.IsInRoleAsync(
                user, FixTrackRoles.Maintenance))
            {
                return RedirectToAction("Index", "Maintenance");
            }

            if (await _userManager.IsInRoleAsync(
                user, FixTrackRoles.Resident))
            {
                return RedirectToAction("Index", "Resident");
            }

            return RedirectToAction("Index", "Home");
        }

        // ==========================================
        // LOGOUT
        // ==========================================

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            TempData["SuccessMessage"] =
                "You have successfully signed out.";

            return RedirectToAction("Index", "Home");
        }

        // ==========================================
        // ACCESS DENIED
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // ==========================================
        // HELPER METHOD
        // ==========================================

        private async Task<IEnumerable<SelectListItem>>
            GetPurokZonesAsync()
        {
            return await _context.PurokZones
                .Where(z => z.IsActive)
                .OrderBy(z => z.Name)
                .Select(z => new SelectListItem
                {
                    Value = z.Id.ToString(),
                    Text = z.Name
                })
                .ToListAsync();
        }
    }
}
