
using FixTrack.Data;
using FixTrack.Models;
using FixTrack.Models.Enums;
using FixTrack.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace FixTrack.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Search(
            string? searchTerm,
            int? categoryId,
            int? purokZoneId,
            HazardLevel? hazardLevelFilter)
        {
            var publicStatuses = new[]
            {
                ReportStatus.Submitted,
                ReportStatus.UnderReview,
                ReportStatus.Assigned,
                ReportStatus.InProgress,
                ReportStatus.Resolved
            };

            var query = _context.Reports
                .AsNoTracking()
                .Where(r => publicStatuses.Contains(r.Status))
                .Include(r => r.Category)
                .Include(r => r.PurokZone)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();

                query = query.Where(r =>
                    r.TrackingNumber.Contains(term) ||
                    r.LandmarkOrStreet.Contains(term) ||
                    r.Description.Contains(term));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(r => r.CategoryId == categoryId.Value);
            }

            if (purokZoneId.HasValue)
            {
                query = query.Where(r => r.PurokZoneId == purokZoneId.Value);
            }

            if (hazardLevelFilter.HasValue)
            {
                query = query.Where(r =>
                    r.HazardLevel == hazardLevelFilter.Value);
            }

            var reports = await query
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new PublicReportItemViewModel
                {
                    TrackingNumber = r.TrackingNumber,
                    CategoryName = r.Category.Name,
                    PurokZoneName = r.PurokZone != null
                        ? r.PurokZone.Name
                        : null,
                    LandmarkOrStreet = r.LandmarkOrStreet,
                    Description = r.Description,
                    HazardLevelLabel = GetHazardLevelLabel(r.HazardLevel),
                    StatusLabel = r.Status.ToString(),
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();

            var model = new PublicReportSearchViewModel
            {
                SearchTerm = searchTerm,
                CategoryId = categoryId,
                PurokZoneId = purokZoneId,
                HazardLevelFilter = hazardLevelFilter,
                Reports = reports,

                Categories = await _context.Categories
                    .AsNoTracking()
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.Name)
                    .Select(c => new SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = c.Name
                    })
                    .ToListAsync(),

                PurokZones = await _context.PurokZones
                    .AsNoTracking()
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.Name)
                    .Select(p => new SelectListItem
                    {
                        Value = p.Id.ToString(),
                        Text = p.Name
                    })
                    .ToListAsync(),

                HazardLevels = Enum.GetValues<HazardLevel>()
                    .Select(h => new SelectListItem
                    {
                        Value = ((int)h).ToString(),
                        Text = GetHazardLevelLabel(h)
                    })
                    .ToList()
            };

            return View(model);
        }

        private static string GetHazardLevelLabel(HazardLevel level)
        {
            return level switch
            {
                HazardLevel.InconvenienceOnly => "Inconvenience Only",
                HazardLevel.RiskOfInjury => "Risk of Injury",
                HazardLevel.NearSchoolOrHospital => "Near School or Hospital",
                HazardLevel.BlocksTheRoad => "Blocks the Road",
                _ => level.ToString()
            };
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}
