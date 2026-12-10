
using FixTrack.Data;
using FixTrack.Data.Seed;
using FixTrack.Models;
using FixTrack.Models.Enums;
using FixTrack.ViewModels;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FixTrack.Controllers
{
    [Authorize(Roles = FixTrackRoles.Maintenance)]
    public class MaintenanceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        private const int MaxCompletionPhotos = 5;
        private const long MaxPhotoSize = 5 * 1024 * 1024;

        public MaintenanceController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        // ==========================================
        // MAINTENANCE DASHBOARD
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            ViewBag.AssignedCount = await _context.Reports
                .CountAsync(r => r.AssignedToUserId == user.Id);

            ViewBag.PendingVerificationCount = await _context.Reports
                .CountAsync(r =>
                    r.AssignedToUserId == user.Id &&
                    r.Status == ReportStatus.Assigned &&
                    r.RecommendedHazardLevel == null);

            ViewBag.InProgressCount = await _context.Reports
                .CountAsync(r =>
                    r.AssignedToUserId == user.Id &&
                    r.Status == ReportStatus.InProgress);

            ViewBag.ResolvedCount = await _context.Reports
                .CountAsync(r =>
                    r.AssignedToUserId == user.Id &&
                    r.Status == ReportStatus.Resolved);

            var assignedReports = await _context.Reports
                .AsNoTracking()
                .Where(r => r.AssignedToUserId == user.Id)
                .Include(r => r.Category)
                .Include(r => r.PurokZone)
                .OrderByDescending(r => r.UpdatedAt)
                .Take(5)
                .ToListAsync();

            return View(assignedReports);
        }

        // ==========================================
        // ASSIGNMENTS
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Assignments()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var reports = await _context.Reports
                .AsNoTracking()
                .Where(r => r.AssignedToUserId == user.Id)
                .Include(r => r.Category)
                .Include(r => r.PurokZone)
                .Include(r => r.Photos)
                .OrderByDescending(r => r.UpdatedAt)
                .ToListAsync();

            return View(reports);
        }

        // ==========================================
        // ASSIGNED REPORT DETAILS
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
                .AsNoTracking()
                .Where(r =>
                    r.Id == id &&
                    r.AssignedToUserId == user.Id)
                .Include(r => r.Category)
                .Include(r => r.PurokZone)
                .Include(r => r.Photos)
                .Include(r => r.StatusLogs)
                    .ThenInclude(log => log.ChangedByUser)
                .FirstOrDefaultAsync();

            if (report == null)
                return NotFound();

            return View(report);
        }

        // ==========================================
        // START WORK - POST
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartWork(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
                .Include(r => r.StatusLogs)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.AssignedToUserId == user.Id);

            if (report == null)
                return NotFound();

            if (report.Status != ReportStatus.Assigned)
            {
                TempData["ErrorMessage"] =
                    "This report is not currently eligible for work to begin.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (!report.RecommendedHazardLevel.HasValue)
            {
                TempData["ErrorMessage"] =
                    "Submit field verification before starting maintenance work.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (!report.ConfirmedHazardLevel.HasValue)
            {
                TempData["ErrorMessage"] =
                    "The official must confirm the final hazard level before maintenance work can begin.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var now = DateTime.UtcNow;

            report.Status = ReportStatus.InProgress;
            report.UpdatedAt = now;

            report.StatusLogs.Add(new ReportStatusLog
            {
                ChangedByUserId = user.Id,
                Action = "Maintenance work started",
                OldValue = ReportStatus.Assigned.ToString(),
                NewValue = ReportStatus.InProgress.ToString(),
                Remarks =
                    "Maintenance work officially started after field verification " +
                    "and official hazard-level confirmation.",
                CreatedAt = now
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Maintenance work has started. The report is now In Progress.";

            return RedirectToAction(nameof(Details), new { id });
        }

        // ==========================================
        // FIELD VERIFICATION - GET
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Verify(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.AssignedToUserId == user.Id);

            if (report == null)
                return NotFound();

            if (report.Status != ReportStatus.Assigned)
            {
                TempData["ErrorMessage"] =
                    "Only reports assigned for verification can be inspected.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (report.RecommendedHazardLevel.HasValue)
            {
                TempData["ErrorMessage"] =
                    "Field verification has already been submitted for this report.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var model = new MaintenanceVerificationViewModel
            {
                ReportId = report.Id
            };

            return View(model);
        }

        // ==========================================
        // FIELD VERIFICATION - POST
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Verify(
            MaintenanceVerificationViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
                .Include(r => r.StatusLogs)
                .FirstOrDefaultAsync(r =>
                    r.Id == model.ReportId &&
                    r.AssignedToUserId == user.Id);

            if (report == null)
                return NotFound();

            if (report.Status != ReportStatus.Assigned)
            {
                TempData["ErrorMessage"] =
                    "This report is no longer awaiting field verification.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = model.ReportId });
            }

            if (report.RecommendedHazardLevel.HasValue)
            {
                TempData["ErrorMessage"] =
                    "Field verification has already been submitted.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = model.ReportId });
            }

            if (!ModelState.IsValid)
                return View(model);

            if (!Enum.IsDefined(
                typeof(HazardLevel),
                model.RecommendedHazardLevel!.Value))
            {
                ModelState.AddModelError(
                    nameof(model.RecommendedHazardLevel),
                    "Please select a valid hazard level.");

                return View(model);
            }

            var now = DateTime.UtcNow;

            report.RecommendedHazardLevel =
                model.RecommendedHazardLevel.Value;

            report.VerificationFindings =
                model.VerificationFindings.Trim();

            report.VerifiedByUserId = user.Id;
            report.VerifiedAt = now;
            report.UpdatedAt = now;

            report.StatusLogs.Add(new ReportStatusLog
            {
                ChangedByUserId = user.Id,
                Action = "Field verification submitted",
                OldValue = report.Status.ToString(),
                NewValue = report.Status.ToString(),
                Remarks =
                    $"Maintenance findings: {report.VerificationFindings} " +
                    $"Recommended hazard level: {report.RecommendedHazardLevel}. " +
                    "Awaiting official confirmation.",
                CreatedAt = now
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Field verification submitted successfully. " +
                "The official will review your findings.";

            return RedirectToAction(
                nameof(Details),
                new { id = report.Id });
        }

        // ==========================================
        // REPAIR COMPLETION - GET
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Complete(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.AssignedToUserId == user.Id);

            if (report == null)
                return NotFound();

            if (report.Status != ReportStatus.InProgress)
            {
                TempData["ErrorMessage"] =
                    "Only reports currently In Progress can be submitted for completion.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (report.CompletionSubmittedAt.HasValue)
            {
                TempData["ErrorMessage"] =
                    "Repair completion has already been submitted for this report.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var model = new MaintenanceCompletionViewModel
            {
                ReportId = report.Id
            };

            return View(model);
        }

        // ==========================================
        // REPAIR COMPLETION - POST
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(
            MaintenanceCompletionViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
                .Include(r => r.StatusLogs)
                .Include(r => r.Photos)
                .FirstOrDefaultAsync(r =>
                    r.Id == model.ReportId &&
                    r.AssignedToUserId == user.Id);

            if (report == null)
                return NotFound();

            if (report.Status != ReportStatus.InProgress)
            {
                TempData["ErrorMessage"] =
                    "This report is no longer eligible for completion submission.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = model.ReportId });
            }

            if (report.CompletionSubmittedAt.HasValue)
            {
                TempData["ErrorMessage"] =
                    "Repair completion has already been submitted.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = model.ReportId });
            }

            var completionNotes = model.CompletionNotes?.Trim();

            if (string.IsNullOrWhiteSpace(completionNotes))
            {
                ModelState.AddModelError(
                    nameof(model.CompletionNotes),
                    "Please describe the repair work completed.");
            }

            var photos = model.Photos?
                .Where(p => p != null && p.Length > 0)
                .ToList() ?? new List<IFormFile>();

            if (photos.Count > MaxCompletionPhotos)
            {
                ModelState.AddModelError(
                    nameof(model.Photos),
                    $"You can upload a maximum of {MaxCompletionPhotos} photos.");
            }

            var allowedExtensions = new[]
            {
                ".jpg", ".jpeg", ".png", ".webp"
            };

            foreach (var photo in photos)
            {
                var extension = Path.GetExtension(
                    Path.GetFileName(photo.FileName)).ToLowerInvariant();

                if (photo.Length > MaxPhotoSize)
                {
                    ModelState.AddModelError(
                        nameof(model.Photos),
                        $"{Path.GetFileName(photo.FileName)} exceeds the 5 MB limit.");

                    continue;
                }

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        nameof(model.Photos),
                        "Only JPG, PNG, and WEBP images are allowed.");
                }
            }

            if (!ModelState.IsValid)
                return View(model);

            var now = DateTime.UtcNow;
            var savedFilePaths = new List<string>();

            var webRoot = _environment.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRoot))
            {
                webRoot = Path.Combine(
                    _environment.ContentRootPath,
                    "wwwroot");
            }

            var uploadFolder = Path.Combine(
                webRoot,
                "uploads",
                "reports");

            try
            {
                if (photos.Count > 0)
                    Directory.CreateDirectory(uploadFolder);

                foreach (var photo in photos)
                {
                    var extension = Path.GetExtension(
                        Path.GetFileName(photo.FileName)).ToLowerInvariant();

                    var storedFileName = $"{Guid.NewGuid():N}{extension}";

                    var physicalPath = Path.Combine(
                        uploadFolder,
                        storedFileName);

                    await using (var stream = new FileStream(
                        physicalPath,
                        FileMode.CreateNew,
                        FileAccess.Write,
                        FileShare.None))
                    {
                        await photo.CopyToAsync(stream);
                    }

                    savedFilePaths.Add(physicalPath);

                    report.Photos.Add(new ReportPhoto
                    {
                        FileName = Path.GetFileName(photo.FileName),
                        FilePath = $"/uploads/reports/{storedFileName}",
                        ContentType = extension switch
                        {
                            ".jpg" or ".jpeg" => "image/jpeg",
                            ".png" => "image/png",
                            ".webp" => "image/webp",
                            _ => "application/octet-stream"
                        },
                        FileSize = photo.Length,
                        IsAfterRepair = true,
                        UploadedByUserId = user.Id,
                        UploadedAt = now
                    });
                }

                report.CompletionNotes = completionNotes!;
                report.CompletionSubmittedByUserId = user.Id;
                report.CompletionSubmittedAt = now;
                report.UpdatedAt = now;

                // The report remains In Progress until an official reviews it.
                report.StatusLogs.Add(new ReportStatusLog
                {
                    ChangedByUserId = user.Id,
                    Action = "Repair completion submitted",
                    OldValue = ReportStatus.InProgress.ToString(),
                    NewValue = ReportStatus.InProgress.ToString(),
                    Remarks =
                        "Maintenance submitted repair completion details. " +
                        $"After-repair photos uploaded: {photos.Count}. " +
                        "Awaiting official review. " + completionNotes,
                    CreatedAt = now
                });

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Repair completion and after-repair photos submitted successfully. " +
                    "The report is awaiting official review.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = report.Id });
            }
            catch
            {
                foreach (var filePath in savedFilePaths)
                {
                    if (System.IO.File.Exists(filePath))
                        System.IO.File.Delete(filePath);
                }

                throw;
            }
        }
    }
}
