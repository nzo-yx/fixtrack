
using FixTrack.Data;
using FixTrack.Data.Seed;
using FixTrack.Models;
using FixTrack.Models.Enums;
using FixTrack.Services;
using FixTrack.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FixTrack.Controllers
{
    [Authorize(Roles = FixTrackRoles.Official)]
    public class OfficialController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly PriorityScoringService _priorityScoringService;

        public OfficialController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            PriorityScoringService priorityScoringService)
        {
            _context = context;
            _userManager = userManager;
            _priorityScoringService = priorityScoringService;
        }

        // ==========================================
        // OFFICIAL DASHBOARD
        // ==========================================

    
        
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            ViewBag.SubmittedCount = await _context.Reports
                .CountAsync(r => r.Status == ReportStatus.Submitted);

            ViewBag.UnderReviewCount = await _context.Reports
                .CountAsync(r => r.Status == ReportStatus.UnderReview);

            ViewBag.AssignedCount = await _context.Reports
                .CountAsync(r => r.Status == ReportStatus.Assigned);

            ViewBag.InProgressCount = await _context.Reports
                .CountAsync(r => r.Status == ReportStatus.InProgress);

            ViewBag.ResolvedCount = await _context.Reports
                .CountAsync(r => r.Status == ReportStatus.Resolved);

            // PRIORITY QUEUE
            // Only include active reports that still require attention.
            var activeReports = await _context.Reports
                .AsNoTracking()
                .Where(r =>
                    r.Status == ReportStatus.Submitted ||
                    r.Status == ReportStatus.UnderReview ||
                    r.Status == ReportStatus.Assigned ||
                    r.Status == ReportStatus.InProgress)
                .Include(r => r.Category)
                .ToListAsync();

            // Sort in memory because EffectivePriority is NotMapped.
            ViewBag.PriorityQueue = activeReports
                .OrderByDescending(r => r.EffectivePriority)
                .ThenByDescending(r => r.PriorityScore)
                .ThenBy(r => r.CreatedAt)
                .Take(5)
                .ToList();

            // RECENT REPORTS
            var recentReports = await _context.Reports
                .AsNoTracking()
                .Include(r => r.Category)
                .Include(r => r.PurokZone)
                .OrderByDescending(r => r.CreatedAt)
                .Take(5)
                .ToListAsync();

            return View(recentReports);
        }


        // ==========================================
        // MANUALLY RECALCULATE PRIORITY SCORES
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecalculateScores()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var activeReports = await _context.Reports
                .Where(r =>
                    r.Status == ReportStatus.Submitted ||
                    r.Status == ReportStatus.UnderReview ||
                    r.Status == ReportStatus.Assigned ||
                    r.Status == ReportStatus.InProgress)
                .ToListAsync();

            foreach (var report in activeReports)
            {
                await _priorityScoringService.CalculateAsync(report);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Priority scores successfully recalculated for {activeReports.Count} active reports.";

            return RedirectToAction(nameof(Index));
        }


        // ==========================================
        // REVIEW REPORTS
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Reports(ReportStatus? status)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            // Only expose the report categories used in the official navigation.
            var allowedStatuses = new[]
            {
                ReportStatus.Submitted,
                ReportStatus.UnderReview,
                ReportStatus.Assigned,
                ReportStatus.InProgress,
                ReportStatus.Resolved
            };

            // With no selected category, retain the existing default:
            // show newly submitted and currently reviewed reports.
            ReportStatus? selectedStatus = status.HasValue &&
                                           allowedStatuses.Contains(status.Value)
                ? status
                : null;

            var reportsQuery = _context.Reports
                .AsNoTracking()
                .Where(r => selectedStatus.HasValue
                    ? r.Status == selectedStatus.Value
                    : r.Status == ReportStatus.Submitted ||
                      r.Status == ReportStatus.UnderReview)
                .Include(r => r.Category)
                .Include(r => r.PurokZone)
                .Include(r => r.Photos);

            var reports = await reportsQuery
                .OrderBy(r => r.CreatedAt)
                .ToListAsync();

            ViewBag.SelectedReportStatus =
                selectedStatus?.ToString() ?? "Pending";

            ViewBag.ReportStatusTitle = selectedStatus switch
            {
                ReportStatus.Submitted => "Submitted Reports",
                ReportStatus.UnderReview => "Reports Under Review",
                ReportStatus.Assigned => "Assigned Reports",
                ReportStatus.InProgress => "Reports In Progress",
                ReportStatus.Resolved => "Resolved Reports",
                _ => "Reports Awaiting Review"
            };

            return View(reports);
        }

        // ==========================================
        // REPORT DETAILS
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
            .AsNoTracking()
            .Include(r => r.Category)
            .Include(r => r.PurokZone)
            .Include(r => r.AssignedToUser)
            .Include(r => r.DuplicateOfReport)
            .Include(r => r.Photos)
            .Include(r => r.StatusLogs)
                .ThenInclude(log => log.ChangedByUser)
            .FirstOrDefaultAsync(r => r.Id == id);

            if (report == null)
                return NotFound();

            await PrepareReviewViewDataAsync(report.Id);

            return View(report);
        }

        // ==========================================
        // START REVIEW
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartReview(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
                .FirstOrDefaultAsync(r => r.Id == id);

            if (report == null)
                return NotFound();

            if (report.Status != ReportStatus.Submitted)
            {
                TempData["ErrorMessage"] =
                    "Only submitted reports can be moved to review.";

                return RedirectToAction(nameof(Details), new { id });
            }

            await RecordDecisionAsync(
                report,
                user.Id,
                "Review started",
                ReportStatus.UnderReview,
                "The official started reviewing this infrastructure concern.");

            TempData["SuccessMessage"] =
                "Report successfully moved to Under Review.";

            return RedirectToAction(nameof(Details), new { id });
        }

        // ==========================================
        // APPROVE REPORT
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(
            OfficialReviewViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
                .FirstOrDefaultAsync(r => r.Id == model.ReportId);

            if (report == null)
                return NotFound();

            if (report.Status != ReportStatus.UnderReview)
            {
                TempData["ErrorMessage"] =
                    "Only reports under review can be approved.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = model.ReportId });
            }

            await RecordDecisionAsync(
                report,
                user.Id,
                "Report approved",
                ReportStatus.UnderReview,
                string.IsNullOrWhiteSpace(model.Remarks)
                    ? "The official approved the report for prioritization."
                    : model.Remarks.Trim());

            TempData["SuccessMessage"] =
                "Report approved for prioritization.";

            return RedirectToAction(
                nameof(Details),
                new { id = model.ReportId });
        }

        // ==========================================
        // REJECT REPORT
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(
            OfficialReviewViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
                .FirstOrDefaultAsync(r => r.Id == model.ReportId);

            if (report == null)
                return NotFound();

            if (report.Status != ReportStatus.UnderReview)
            {
                TempData["ErrorMessage"] =
                    "Only reports under review can be rejected.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = model.ReportId });
            }

            if (string.IsNullOrWhiteSpace(model.Remarks))
            {
                TempData["ErrorMessage"] =
                    "Please provide a reason for rejecting the report.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = model.ReportId });
            }

            report.AssignedToUserId = null;
            report.DuplicateOfReportId = null;

            await RecordDecisionAsync(
                report,
                user.Id,
                "Report rejected",
                ReportStatus.Rejected,
                model.Remarks.Trim());

            TempData["SuccessMessage"] =
                "Report successfully rejected.";

            return RedirectToAction(
                nameof(Details),
                new { id = model.ReportId });
        }

        // ==========================================
        // MARK REPORT AS DUPLICATE
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkDuplicate(
            OfficialReviewViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
                .FirstOrDefaultAsync(r => r.Id == model.ReportId);

            if (report == null)
                return NotFound();

            if (report.Status != ReportStatus.UnderReview)
            {
                TempData["ErrorMessage"] =
                    "Only reports under review can be marked as duplicates.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = model.ReportId });
            }

            if (!model.DuplicateOfReportId.HasValue)
            {
                TempData["ErrorMessage"] =
                    "Please select the original report.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = model.ReportId });
            }

            if (model.DuplicateOfReportId.Value == report.Id)
            {
                TempData["ErrorMessage"] =
                    "A report cannot be a duplicate of itself.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = model.ReportId });
            }

            var originalReport = await _context.Reports
                .FirstOrDefaultAsync(r =>
                    r.Id == model.DuplicateOfReportId.Value &&
                    r.Status != ReportStatus.Rejected &&
                    r.Status != ReportStatus.Duplicate &&
                    r.Status != ReportStatus.Withdrawn);

            if (originalReport == null)
            {
                TempData["ErrorMessage"] =
                    "The selected original report does not exist or is unavailable.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = model.ReportId });
            }

            report.AssignedToUserId = null;
            report.DuplicateOfReportId = originalReport.Id;

            var remarks = string.IsNullOrWhiteSpace(model.Remarks)
                ? $"This report duplicates {originalReport.TrackingNumber}."
                : $"{model.Remarks.Trim()} Original report: {originalReport.TrackingNumber}.";

            await RecordDecisionAsync(
                report,
                user.Id,
                "Report marked as duplicate",
                ReportStatus.Duplicate,
                remarks);

            // Recalculate the original report after the duplicate link is saved,
            // so the frequency query includes this newly linked report.
            await _priorityScoringService.CalculateAsync(originalReport);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Report successfully marked as duplicate.";

            return RedirectToAction(
                nameof(Details),
                new { id = model.ReportId });
        }

        // ==========================================
        // EDIT / MANAGE OFFICIAL REVIEW
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> EditReview(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (report == null)
                return NotFound();

            if (!CanManageReview(report.Status))
            {
                TempData["ErrorMessage"] =
                    "This report is not available for review management.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (HasMaintenanceFeedback(report))
            {
                TempData["ErrorMessage"] =
                    "Review management is locked because maintenance has submitted field verification feedback.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var model = new EditOfficialReviewViewModel
            {
                ReportId = report.Id,
                OfficialReviewNotes = report.OfficialReviewNotes ?? string.Empty,
                Decision = report.Status.ToString(),
                AssignedToUserId = report.AssignedToUserId,
                DuplicateOfReportId = report.DuplicateOfReportId,
                LocationImportance = report.LocationImportance
            };

            await PrepareReviewViewDataAsync(report.Id);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditReview(
            EditOfficialReviewViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
                .FirstOrDefaultAsync(r => r.Id == model.ReportId);

            if (report == null)
                return NotFound();

            if (!CanManageReview(report.Status))
            {
                TempData["ErrorMessage"] =
                    "This report is not available for review management.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = model.ReportId });
            }

            if (HasMaintenanceFeedback(report))
            {
                TempData["ErrorMessage"] =
                    "Review management is locked because maintenance has submitted field verification feedback.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = model.ReportId });
            }

            if (!Enum.TryParse<ReportStatus>(
                    model.Decision,
                    true,
                    out var newStatus) ||
                !IsAllowedReviewDecision(newStatus))
            {
                ModelState.AddModelError(
                    nameof(model.Decision),
                    "Please select a valid review decision.");
            }

            if (string.IsNullOrWhiteSpace(model.ChangeReason))
            {
                ModelState.AddModelError(
                    nameof(model.ChangeReason),
                    "Please explain why these review changes are being made.");
            }

            if (model.LocationImportance.HasValue &&
                !Enum.IsDefined(
                    typeof(LocationImportance),
                    model.LocationImportance.Value))
            {
                ModelState.AddModelError(
                    nameof(model.LocationImportance),
                    "Please select a valid location classification.");
            }

            ApplicationUser? selectedWorker = null;
            Report? selectedOriginal = null;

            if (ModelState.IsValid && newStatus == ReportStatus.Assigned)
            {
                if (string.IsNullOrWhiteSpace(model.AssignedToUserId))
                {
                    ModelState.AddModelError(
                        nameof(model.AssignedToUserId),
                        "Please select a maintenance worker for an assigned report.");
                }
                else
                {
                    selectedWorker = await _userManager.FindByIdAsync(
                        model.AssignedToUserId);

                    if (selectedWorker == null ||
                        !selectedWorker.IsActive ||
                        !await _userManager.IsInRoleAsync(
                            selectedWorker,
                            FixTrackRoles.Maintenance))
                    {
                        ModelState.AddModelError(
                            nameof(model.AssignedToUserId),
                            "The selected maintenance worker is invalid or inactive.");

                        selectedWorker = null;
                    }
                }
            }

            if (ModelState.IsValid && newStatus == ReportStatus.Duplicate)
            {
                if (!model.DuplicateOfReportId.HasValue)
                {
                    ModelState.AddModelError(
                        nameof(model.DuplicateOfReportId),
                        "Please select the original report.");
                }
                else if (model.DuplicateOfReportId.Value == report.Id)
                {
                    ModelState.AddModelError(
                        nameof(model.DuplicateOfReportId),
                        "A report cannot be a duplicate of itself.");
                }
                else
                {
                    selectedOriginal = await _context.Reports
                        .FirstOrDefaultAsync(r =>
                            r.Id == model.DuplicateOfReportId.Value &&
                            r.Status != ReportStatus.Rejected &&
                            r.Status != ReportStatus.Duplicate &&
                            r.Status != ReportStatus.Withdrawn);

                    if (selectedOriginal == null)
                    {
                        ModelState.AddModelError(
                            nameof(model.DuplicateOfReportId),
                            "The selected original report does not exist or is unavailable.");
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                await PrepareReviewViewDataAsync(report.Id);
                return View(model);
            }

            var reason = model.ChangeReason.Trim();
            var now = DateTime.UtcNow;

            var oldAssignedWorker = string.IsNullOrWhiteSpace(report.AssignedToUserId)
                ? null
                : await _userManager.FindByIdAsync(report.AssignedToUserId);

            var oldOriginalReport = report.DuplicateOfReportId.HasValue
                ? await _context.Reports
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.Id == report.DuplicateOfReportId.Value)
                : null;

            var oldStatus = report.Status;
            var oldAssignedId = report.AssignedToUserId;
            var oldDuplicateId = report.DuplicateOfReportId;
            var oldNotes = report.OfficialReviewNotes;
            var oldLocationImportance = report.LocationImportance;

            report.Status = newStatus;

            report.AssignedToUserId =
                newStatus == ReportStatus.Assigned
                    ? selectedWorker?.Id
                    : null;

            report.DuplicateOfReportId =
                newStatus == ReportStatus.Duplicate
                    ? selectedOriginal?.Id
                    : null;

            report.LocationImportance = model.LocationImportance;

            var newNotes = model.OfficialReviewNotes?.Trim();

            report.OfficialReviewNotes =
                string.IsNullOrWhiteSpace(newNotes)
                    ? null
                    : newNotes;

            report.OfficialReviewEditedByUserId = user.Id;
            report.OfficialReviewEditedAt = now;
            report.UpdatedAt = now;

            if (oldStatus != report.Status)
            {
                AddReviewHistory(
                    report.Id,
                    user.Id,
                    "Review decision changed",
                    oldStatus.ToString(),
                    report.Status.ToString(),
                    reason,
                    now);
            }

            if (oldAssignedId != report.AssignedToUserId)
            {
                var oldWorkerName = oldAssignedWorker?.FullName ?? "No worker";
                var newWorkerName = selectedWorker?.FullName ?? "No worker";

                AddReviewHistory(
                    report.Id,
                    user.Id,
                    "Maintenance assignment changed",
                    oldWorkerName,
                    newWorkerName,
                    reason,
                    now);
            }

            if (oldDuplicateId != report.DuplicateOfReportId)
            {
                var oldTrackingNumber =
                    oldOriginalReport?.TrackingNumber ?? "No original report";

                var newTrackingNumber =
                    selectedOriginal?.TrackingNumber ?? "No original report";

                AddReviewHistory(
                    report.Id,
                    user.Id,
                    "Duplicate relationship changed",
                    oldTrackingNumber,
                    newTrackingNumber,
                    reason,
                    now);
            }

            if (oldLocationImportance != report.LocationImportance)
            {
                var oldLocationLabel =
                    oldLocationImportance?.ToString() ?? "Not classified";

                var newLocationLabel =
                    report.LocationImportance?.ToString() ?? "Not classified";

                AddReviewHistory(
                    report.Id,
                    user.Id,
                    "Location importance classification changed",
                    oldLocationLabel,
                    newLocationLabel,
                    reason,
                    now);
            }

            if (oldNotes != report.OfficialReviewNotes)
            {
                AddReviewHistory(
                    report.Id,
                    user.Id,
                    "Official review notes edited",
                    oldNotes ?? "No previous review notes",
                    report.OfficialReviewNotes ?? "Review notes cleared",
                    reason,
                    now);
            }

            await _context.SaveChangesAsync();

            // Recalculate this report after its location classification is saved.
            await _priorityScoringService.CalculateAsync(report);

            // A changed duplicate relationship affects the frequency score
            // of both the previous and the newly selected original report.
            var affectedOriginalIds = new[] { oldDuplicateId, report.DuplicateOfReportId }
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .Distinct()
                .ToList();

            foreach (var originalId in affectedOriginalIds)
            {
                var originalReportForScoring = await _context.Reports
                    .FirstOrDefaultAsync(r => r.Id == originalId);

                if (originalReportForScoring != null)
                {
                    await _priorityScoringService.CalculateAsync(
                        originalReportForScoring);
                }
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Review management changes were successfully saved.";

            return RedirectToAction(
                nameof(Details),
                new { id = model.ReportId });
        }

        // ==========================================
        // ASSIGN MAINTENANCE FOR FIELD VERIFICATION
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignMaintenance(
            int id,
            string maintenanceUserId,
            string? remarks)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
                .FirstOrDefaultAsync(r => r.Id == id);

            if (report == null)
                return NotFound();

            if (report.Status != ReportStatus.UnderReview)
            {
                TempData["ErrorMessage"] =
                    "Only reports under review can be assigned for field verification.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (string.IsNullOrWhiteSpace(maintenanceUserId))
            {
                TempData["ErrorMessage"] =
                    "Please select a maintenance worker.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var maintenanceWorker = await _userManager.FindByIdAsync(
                maintenanceUserId);

            if (maintenanceWorker == null ||
                !maintenanceWorker.IsActive ||
                !await _userManager.IsInRoleAsync(
                    maintenanceWorker,
                    FixTrackRoles.Maintenance))
            {
                TempData["ErrorMessage"] =
                    "The selected maintenance worker is invalid or inactive.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var oldStatus = report.Status;

            report.AssignedToUserId = maintenanceWorker.Id;
            report.Status = ReportStatus.Assigned;
            report.UpdatedAt = DateTime.UtcNow;

            _context.ReportStatusLogs.Add(new ReportStatusLog
            {
                ReportId = report.Id,
                ChangedByUserId = user.Id,
                Action = "Assigned for field verification",
                OldValue = oldStatus.ToString(),
                NewValue = ReportStatus.Assigned.ToString(),
                Remarks = string.IsNullOrWhiteSpace(remarks)
                    ? $"Assigned to {maintenanceWorker.FullName} for on-site inspection."
                    : remarks.Trim(),
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Report successfully assigned for field verification.";

            return RedirectToAction(nameof(Details), new { id });
        }


        // ==========================================
        // CONFIRM FINAL HAZARD LEVEL
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmHazardLevel(
            int reportId,
            HazardLevel confirmedHazardLevel,
            string? remarks)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var report = await _context.Reports
                .FirstOrDefaultAsync(r => r.Id == reportId);

            if (report == null)
                return NotFound();

            // Maintenance must submit field verification first.
            if (!report.RecommendedHazardLevel.HasValue ||
                string.IsNullOrWhiteSpace(report.VerificationFindings))
            {
                TempData["ErrorMessage"] =
                    "Maintenance must submit field verification before the hazard level can be confirmed.";

                return RedirectToAction(nameof(Details), new { id = reportId });
            }

            // Prevent accidental overwriting of an existing confirmation.
            if (report.ConfirmedHazardLevel.HasValue)
            {
                TempData["ErrorMessage"] =
                    "The final hazard level has already been confirmed.";

                return RedirectToAction(nameof(Details), new { id = reportId });
            }

            if (!Enum.IsDefined(typeof(HazardLevel), confirmedHazardLevel))
            {
                TempData["ErrorMessage"] =
                    "Please select a valid hazard level.";

                return RedirectToAction(nameof(Details), new { id = reportId });
            }

            if (!string.IsNullOrWhiteSpace(remarks) && remarks.Trim().Length > 1000)
            {
                TempData["ErrorMessage"] =
                    "Confirmation remarks cannot exceed 1,000 characters.";

                return RedirectToAction(nameof(Details), new { id = reportId });
            }

            var now = DateTime.UtcNow;

            report.ConfirmedHazardLevel = confirmedHazardLevel;
            report.HazardLevelConfirmedByUserId = user.Id;
            report.HazardLevelConfirmedAt = now;
            report.UpdatedAt = now;

            _context.ReportStatusLogs.Add(new ReportStatusLog
            {
                ReportId = report.Id,
                ChangedByUserId = user.Id,
                Action = "Final hazard level confirmed",
                OldValue = report.RecommendedHazardLevel.Value.ToString(),
                NewValue = confirmedHazardLevel.ToString(),
                Remarks = string.IsNullOrWhiteSpace(remarks)
                    ? "The official reviewed the maintenance findings and confirmed the final hazard level."
                    : remarks.Trim(),
                CreatedAt = now
            });

            await _priorityScoringService.CalculateAsync(report);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "The final hazard level has been successfully confirmed.";

            return RedirectToAction(nameof(Details), new { id = reportId });
        }


        // ==========================================
        // HELPER METHODS
        // ==========================================

        private static bool CanManageReview(ReportStatus status)
        {
            return status == ReportStatus.UnderReview ||
                   status == ReportStatus.Assigned ||
                   status == ReportStatus.Rejected ||
                   status == ReportStatus.Duplicate;
        }

        private static bool IsAllowedReviewDecision(ReportStatus status)
        {
            return status == ReportStatus.UnderReview ||
                   status == ReportStatus.Assigned ||
                   status == ReportStatus.Rejected ||
                   status == ReportStatus.Duplicate;
        }

        private static bool HasMaintenanceFeedback(Report report)
        {
            return report.RecommendedHazardLevel.HasValue ||
                   !string.IsNullOrWhiteSpace(report.VerificationFindings);
        }

        private async Task PrepareReviewViewDataAsync(int reportId)
        {
            var maintenanceWorkers = await _userManager
                .GetUsersInRoleAsync(FixTrackRoles.Maintenance);

            ViewBag.MaintenanceWorkers = maintenanceWorkers
                .Where(worker => worker.IsActive)
                .OrderBy(worker => worker.FullName)
                .ToList();

            var duplicateCandidates = await _context.Reports
                .AsNoTracking()
                .Where(r =>
                    r.Id != reportId &&
                    (r.Status == ReportStatus.Assigned ||
                     r.Status == ReportStatus.UnderReview ||
                     r.Status == ReportStatus.InProgress ||
                     r.Status == ReportStatus.Resolved))
                .Include(r => r.Category)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            ViewBag.DuplicateCandidates = duplicateCandidates;
        }

        private void AddReviewHistory(
            int reportId,
            string officialId,
            string action,
            string oldValue,
            string newValue,
            string reason,
            DateTime createdAt)
        {
            _context.ReportStatusLogs.Add(new ReportStatusLog
            {
                ReportId = reportId,
                ChangedByUserId = officialId,
                Action = action,
                OldValue = oldValue,
                NewValue = newValue,
                Remarks = reason,
                CreatedAt = createdAt
            });
        }

        // ==========================================
        // RECORD REVIEW DECISION
        // ==========================================

        private async Task RecordDecisionAsync(
            Report report,
            string officialId,
            string action,
            ReportStatus newStatus,
            string remarks)
        {
            var oldStatus = report.Status;

            report.Status = newStatus;
            report.UpdatedAt = DateTime.UtcNow;

            report.StatusLogs.Add(new ReportStatusLog
            {
                ChangedByUserId = officialId,
                Action = action,
                OldValue = oldStatus.ToString(),
                NewValue = newStatus.ToString(),
                Remarks = remarks,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
        }
    }
}
