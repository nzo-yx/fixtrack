
using FixTrack.Data;
using FixTrack.Data.Seed;
using FixTrack.Models;
using FixTrack.Models.Enums;
using FixTrack.ViewModels;
using FixTrack.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

using System.Security.Cryptography;

namespace FixTrack.Controllers
{
    [Authorize(Roles = FixTrackRoles.Resident)]
    public class ReportController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;
        private readonly PriorityScoringService _priorityScoringService;

        private const int MaxPhotos = 3;
        private const long MaxPhotoSize = 5 * 1024 * 1024;

        private static readonly string[] AllowedExtensions =
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        public ReportController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment,
            PriorityScoringService priorityScoringService)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
            _priorityScoringService = priorityScoringService;
        }

        // ==========================================
        // MY REPORTS
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> MyReports()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
            {
                return Forbid();
            }

            var reports = await _context.Reports
                .AsNoTracking()
                .Where(r => r.ResidentId == user.Id)
                .Include(r => r.Category)
                .Include(r => r.PurokZone)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(reports);
        }

        // ==========================================
        // REPORT DETAILS AND TRACKING TIMELINE
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
            {
                return Forbid();
            }

            var report = await _context.Reports
                .AsNoTracking()
                .Include(r => r.Category)
                .Include(r => r.PurokZone)
                .Include(r => r.Photos)
                .Include(r => r.StatusLogs)
                    .ThenInclude(log => log.ChangedByUser)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.ResidentId == user.Id);

            if (report == null)
            {
                return NotFound();
            }

            return View(report);
        }

        // ==========================================
        // EDIT REPORT - GET
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
            {
                return Forbid();
            }

            var report = await _context.Reports
                .Include(r => r.Photos)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.ResidentId == user.Id);

            if (report == null)
            {
                return NotFound();
            }

            if (report.Status != ReportStatus.Submitted)
            {
                TempData["ErrorMessage"] =
                    "This report can no longer be edited because it has already been reviewed or processed.";

                return RedirectToAction("Details", new { id });
            }

            var model = new CreateReportViewModel
            {
                CategoryId = report.CategoryId,
                HazardLevel = report.HazardLevel,
                PurokZoneId = report.PurokZoneId,
                LandmarkOrStreet = report.LandmarkOrStreet,
                Latitude = report.Latitude,
                Longitude = report.Longitude,
                Description = report.Description
            };

            ViewBag.ExistingPhotos = report.Photos.ToList();

            await LoadDropdownsAsync(model);

            return View(model);
        }

        // ==========================================
        // EDIT REPORT - POST
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            CreateReportViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
            {
                return Forbid();
            }

            var report = await _context.Reports
                .Include(r => r.Photos)
                .Include(r => r.StatusLogs)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.ResidentId == user.Id);

            if (report == null)
            {
                return NotFound();
            }

            if (report.Status != ReportStatus.Submitted)
            {
                TempData["ErrorMessage"] =
                    "This report can no longer be edited because it has already been reviewed or processed.";

                return RedirectToAction("Details", new { id });
            }

            // Validate category
            var categoryExists = await _context.Categories
                .AnyAsync(c => c.Id == model.CategoryId && c.IsActive);

            if (!categoryExists)
            {
                ModelState.AddModelError(
                    nameof(model.CategoryId),
                    "Please select a valid concern category.");
            }

            // Validate Purok / Zone
            if (model.PurokZoneId.HasValue)
            {
                var zoneExists = await _context.PurokZones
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

            // Validate hazard level
            if (!Enum.IsDefined(typeof(HazardLevel), model.HazardLevel))
            {
                ModelState.AddModelError(
                    nameof(model.HazardLevel),
                    "Please select a valid hazard level.");
            }

            // Validate map coordinates
            ValidateCoordinates(model);

            // Get newly uploaded photos
            var photos = model.Photos?
                .Where(p => p != null && p.Length > 0)
                .ToList() ?? new List<IFormFile>();

            // Identify existing photos selected for removal.
            // Only photos belonging to this report can be removed.
            var photosToRemove = report.Photos
                .Where(p => model.RemovePhotoIds.Contains(p.Id))
                .ToList();

            if (photos.Count > MaxPhotos)
            {
                ModelState.AddModelError(
                    nameof(model.Photos),
                    $"You can upload a maximum of {MaxPhotos} photos.");
            }

            // Validate each newly uploaded photo
            foreach (var photo in photos)
            {
                if (photo.Length > MaxPhotoSize)
                {
                    ModelState.AddModelError(
                        nameof(model.Photos),
                        $"{photo.FileName} exceeds the 5 MB limit.");

                    continue;
                }

                if (!await IsValidImageAsync(photo))
                {
                    ModelState.AddModelError(
                        nameof(model.Photos),
                        $"{photo.FileName} is not a supported image. Use JPG, PNG, or WEBP.");
                }
            }

            // Return if validation fails
            if (!ModelState.IsValid)
            {
                ViewBag.ExistingPhotos = report.Photos.ToList();

                await LoadDropdownsAsync(model);

                return View(model);
            }

            // Check total photo limit
            if (report.Photos.Count - photosToRemove.Count + photos.Count > MaxPhotos)
            {
                ModelState.AddModelError(
                    nameof(model.Photos),
                    $"This report can have a maximum of {MaxPhotos} photos in total.");

                ViewBag.ExistingPhotos = report.Photos.ToList();

                await LoadDropdownsAsync(model);

                return View(model);
            }

            // Save original values for tracking history
            var oldCategoryId = report.CategoryId;
            var oldHazardLevel = report.HazardLevel;
            var oldPurokZoneId = report.PurokZoneId;
            var oldLandmark = report.LandmarkOrStreet;
            var oldDescription = report.Description;
            var oldLatitude = report.Latitude;
            var oldLongitude = report.Longitude;

            var now = DateTime.UtcNow;

            // Update report information
            report.CategoryId = model.CategoryId;
            report.HazardLevel = model.HazardLevel;
            report.PurokZoneId = model.PurokZoneId;
            report.LandmarkOrStreet = model.LandmarkOrStreet.Trim();
            report.Latitude = model.Latitude;
            report.Longitude = model.Longitude;
            report.Description = model.Description.Trim();
            report.UpdatedAt = now;

            // Track newly uploaded files in case saving fails.
            var savedFilePaths = new List<string>();

            // Store physical paths for selected photos.
            // File names are generated by this application and stored under uploads/reports.
            var removedPhotoPaths = photosToRemove
                .Select(photo => Path.Combine(
                    _environment.WebRootPath,
                    "uploads",
                    "reports",
                    Path.GetFileName(photo.FilePath)))
                .ToList();

            try
            {
                // Remove selected photo records from this report.
                if (photosToRemove.Count > 0)
                {
                    _context.ReportPhotos.RemoveRange(photosToRemove);
                }

                if (photos.Count > 0)
                {
                    var uploadFolder = Path.Combine(
                        _environment.WebRootPath,
                        "uploads",
                        "reports");

                    Directory.CreateDirectory(uploadFolder);

                    foreach (var photo in photos)
                    {
                        var extension = Path.GetExtension(
                            Path.GetFileName(photo.FileName))
                            .ToLowerInvariant();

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
                            ContentType = GetImageContentType(extension),
                            FileSize = photo.Length,
                            IsAfterRepair = false,
                            UploadedByUserId = user.Id,
                            UploadedAt = now
                        });
                    }
                }

                // Record changes in tracking history
                var changes = new List<string>();

                if (oldCategoryId != report.CategoryId)
                    changes.Add("Category updated.");

                if (oldHazardLevel != report.HazardLevel)
                    changes.Add("Hazard level updated.");

                if (oldPurokZoneId != report.PurokZoneId)
                    changes.Add("Purok/Zone updated.");

                if (oldLandmark != report.LandmarkOrStreet)
                    changes.Add("Street/Landmark updated.");

                if (oldDescription != report.Description)
                    changes.Add("Description updated.");

                if (oldLatitude != report.Latitude ||
                    oldLongitude != report.Longitude)
                {
                    changes.Add("Map location updated.");
                }

                if (photos.Count > 0)
                    changes.Add($"{photos.Count} photo(s) added.");

                if (photosToRemove.Count > 0)
                    changes.Add($"{photosToRemove.Count} photo(s) removed.");

                report.StatusLogs.Add(new ReportStatusLog
                {
                    ChangedByUserId = user.Id,
                    Action = "Report details updated",
                    OldValue = "Previous report information",
                    NewValue = "Updated report information",
                    Remarks = changes.Count > 0
                        ? string.Join(" ", changes)
                        : "Report details were reviewed and saved.",
                    CreatedAt = now
                });

                await _context.SaveChangesAsync();

                // Delete physical files only after the database save succeeds.
                foreach (var filePath in removedPhotoPaths)
                {
                    try
                    {
                        if (System.IO.File.Exists(filePath))
                        {
                            System.IO.File.Delete(filePath);
                        }
                    }
                    catch (IOException)
                    {
                        // Keep the successful database update if file cleanup fails.
                    }
                    catch (UnauthorizedAccessException)
                    {
                        // Keep the successful database update if file cleanup fails.
                    }
                }

                TempData["SuccessMessage"] =
                    "Your report has been successfully updated.";

                return RedirectToAction("Details", new { id = report.Id });
            }
            catch
            {
                // Remove only newly created files if saving fails.
                foreach (var filePath in savedFilePaths)
                {
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }

                throw;
            }
        }

        // ==========================================
        // WITHDRAW REPORT
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Withdraw(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
            {
                return Forbid();
            }

            var report = await _context.Reports
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.ResidentId == user.Id);

            if (report == null)
            {
                return NotFound();
            }

            if (report.Status != ReportStatus.Submitted)
            {
                TempData["ErrorMessage"] =
                    "This report can no longer be withdrawn because it has already been reviewed or processed.";

                return RedirectToAction("Details", new { id = report.Id });
            }

            var now = DateTime.UtcNow;
            var oldStatus = report.Status;

            report.Status = ReportStatus.Withdrawn;
            report.UpdatedAt = now;

            report.StatusLogs.Add(new ReportStatusLog
            {
                ChangedByUserId = user.Id,
                Action = "Report withdrawn",
                OldValue = oldStatus.ToString(),
                NewValue = ReportStatus.Withdrawn.ToString(),
                Remarks = "The resident withdrew this report.",
                CreatedAt = now
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Your report has been successfully withdrawn.";

            return RedirectToAction("Details", new { id = report.Id });
        }

        // ==========================================
        // CREATE REPORT - GET
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new CreateReportViewModel();

            await LoadDropdownsAsync(model);

            return View(model);
        }

        // ==========================================
        // CREATE REPORT - POST
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            CreateReportViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
            {
                return Forbid();
            }

            // Validate category
            var categoryExists = await _context.Categories
                .AnyAsync(c =>
                    c.Id == model.CategoryId &&
                    c.IsActive);

            if (!categoryExists)
            {
                ModelState.AddModelError(
                    nameof(model.CategoryId),
                    "Please select a valid concern category.");
            }

            // Validate Purok / Zone
            if (model.PurokZoneId.HasValue)
            {
                var zoneExists = await _context.PurokZones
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

            // Validate hazard level
            if (!Enum.IsDefined(typeof(HazardLevel), model.HazardLevel))
            {
                ModelState.AddModelError(
                    nameof(model.HazardLevel),
                    "Please select a valid hazard level.");
            }

            // Validate map coordinates
            ValidateCoordinates(model);

            // Validate photos
            var photos = model.Photos?
                .Where(p => p != null && p.Length > 0)
                .ToList() ?? new List<IFormFile>();

            if (photos.Count > MaxPhotos)
            {
                ModelState.AddModelError(
                    nameof(model.Photos),
                    $"You can upload a maximum of {MaxPhotos} photos.");
            }

            foreach (var photo in photos)
            {
                if (photo.Length > MaxPhotoSize)
                {
                    ModelState.AddModelError(
                        nameof(model.Photos),
                        $"{photo.FileName} exceeds the 5 MB limit.");

                    continue;
                }

                if (!await IsValidImageAsync(photo))
                {
                    ModelState.AddModelError(
                        nameof(model.Photos),
                        $"{photo.FileName} is not a supported image. Use JPG, PNG, or WEBP.");
                }
            }

            // Return if validation fails
            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync(model);

                return View(model);
            }

            // Generate tracking number
            var trackingNumber = await GenerateTrackingNumberAsync();

            // Create report
            var now = DateTime.UtcNow;

            var report = new Report
            {
                TrackingNumber = trackingNumber,

                ResidentId = user.Id,

                CategoryId = model.CategoryId,

                PurokZoneId = model.PurokZoneId,

                HazardLevel = model.HazardLevel,

                LandmarkOrStreet = model.LandmarkOrStreet.Trim(),

                Latitude = model.Latitude,

                Longitude = model.Longitude,

                Description = model.Description.Trim(),

                Status = ReportStatus.Submitted,

                CreatedAt = now,

                UpdatedAt = now
            };

            await _priorityScoringService.CalculateAsync(report);

            // Initial status history
            report.StatusLogs.Add(new ReportStatusLog
            {
                ChangedByUserId = user.Id,

                Action = "Report submitted",

                OldValue = null,

                NewValue = ReportStatus.Submitted.ToString(),

                Remarks = "Resident submitted a new infrastructure concern.",

                CreatedAt = now
            });

            // Save photos
            var savedFilePaths = new List<string>();

            try
            {
                if (photos.Count > 0)
                {
                    var uploadFolder = Path.Combine(
                        _environment.WebRootPath,
                        "uploads",
                        "reports");

                    Directory.CreateDirectory(uploadFolder);

                    foreach (var photo in photos)
                    {
                        var extension = Path.GetExtension(
                            Path.GetFileName(photo.FileName))
                            .ToLowerInvariant();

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

                            ContentType = GetImageContentType(extension),

                            FileSize = photo.Length,

                            IsAfterRepair = false,

                            UploadedByUserId = user.Id,

                            UploadedAt = now
                        });
                    }
                }

                // Save report to database
                _context.Reports.Add(report);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    $"Your report was submitted successfully! Tracking Number: {trackingNumber}";

                return RedirectToAction(
                    "Details",
                    new { id = report.Id });
            }
            catch
            {
                // Remove uploaded files if database saving fails.
                foreach (var filePath in savedFilePaths)
                {
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }

                throw;
            }
        }

        // ==========================================
        // VALIDATE MAP COORDINATES
        // ==========================================

        private void ValidateCoordinates(CreateReportViewModel model)
        {
            if (!model.Latitude.HasValue || !model.Longitude.HasValue)
            {
                ModelState.AddModelError(
                    nameof(model.Latitude),
                    "Please pin the location of the concern on the map.");

                return;
            }

            if (model.Latitude.Value < -90 ||
                model.Latitude.Value > 90 ||
                model.Longitude.Value < -180 ||
                model.Longitude.Value > 180)
            {
                ModelState.AddModelError(
                    nameof(model.Latitude),
                    "The selected map coordinates are invalid.");
            }
        }

        // ==========================================
        // LOAD DROPDOWN OPTIONS
        // ==========================================

        private async Task LoadDropdownsAsync(
            CreateReportViewModel model)
        {
            model.Categories = await _context.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name
                })
                .ToListAsync();

            model.PurokZones = await _context.PurokZones
                .Where(z => z.IsActive)
                .OrderBy(z => z.Name)
                .Select(z => new SelectListItem
                {
                    Value = z.Id.ToString(),
                    Text = z.Name
                })
                .ToListAsync();
        }

        // ==========================================
        // GENERATE UNIQUE TRACKING NUMBER
        // ==========================================

        private async Task<string> GenerateTrackingNumberAsync()
        {
            string trackingNumber;

            do
            {
                var randomCode = Convert.ToHexString(
                    RandomNumberGenerator.GetBytes(4));

                trackingNumber =
                    $"FT-{DateTime.UtcNow:yyyyMMdd}-{randomCode}";

            } while (await _context.Reports.AnyAsync(
                r => r.TrackingNumber == trackingNumber));

            return trackingNumber;
        }

        // ==========================================
        // VALIDATE IMAGE CONTENT
        // ==========================================

        private async Task<bool> IsValidImageAsync(IFormFile photo)
        {
            var extension = Path.GetExtension(
                Path.GetFileName(photo.FileName))
                .ToLowerInvariant();

            if (!AllowedExtensions.Contains(extension))
            {
                return false;
            }

            var expectedContentType = GetImageContentType(extension);

            if (!string.Equals(
                photo.ContentType,
                expectedContentType,
                StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            byte[] header = new byte[12];

            await using var stream = photo.OpenReadStream();

            var bytesRead = await stream.ReadAsync(
                header.AsMemory(0, header.Length));

            if (extension == ".jpg" || extension == ".jpeg")
            {
                return bytesRead >= 3 &&
                       header[0] == 0xFF &&
                       header[1] == 0xD8 &&
                       header[2] == 0xFF;
            }

            if (extension == ".png")
            {
                return bytesRead >= 8 &&
                       header[0] == 0x89 &&
                       header[1] == 0x50 &&
                       header[2] == 0x4E &&
                       header[3] == 0x47 &&
                       header[4] == 0x0D &&
                       header[5] == 0x0A &&
                       header[6] == 0x1A &&
                       header[7] == 0x0A;
            }

            if (extension == ".webp")
            {
                return bytesRead >= 12 &&
                       header[0] == (byte)'R' &&
                       header[1] == (byte)'I' &&
                       header[2] == (byte)'F' &&
                       header[3] == (byte)'F' &&
                       header[8] == (byte)'W' &&
                       header[9] == (byte)'E' &&
                       header[10] == (byte)'B' &&
                       header[11] == (byte)'P';
            }

            return false;
        }

        // ==========================================
        // IMAGE CONTENT TYPE
        // ==========================================

        private static string GetImageContentType(string extension)
        {
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };
        }
    }
}
