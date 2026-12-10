
using FixTrack.Data;
using FixTrack.Models;
using FixTrack.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace FixTrack.Services
{
    public class PriorityScoringService
    {
        private readonly ApplicationDbContext _context;

        public PriorityScoringService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task CalculateAsync(Report report)
        {
            int hazardPoints = GetHazardPoints(
                report.ConfirmedHazardLevel ?? report.HazardLevel);

            int locationPoints = GetLocationPoints(
                report.LocationImportance);

            int frequencyPoints = await GetFrequencyPointsAsync(report);

            int waitingTimePoints = GetWaitingTimePoints(report);

            int totalScore =
                hazardPoints +
                locationPoints +
                frequencyPoints +
                waitingTimePoints;

            report.PriorityScore = Math.Clamp(totalScore, 0, 100);

            report.CalculatedPriority = report.PriorityScore switch
            {
                >= 80 => PriorityLevel.Critical,
                >= 60 => PriorityLevel.High,
                >= 35 => PriorityLevel.Medium,
                _ => PriorityLevel.Low
            };
        }

        private static int GetHazardPoints(HazardLevel hazard)
        {
            return hazard switch
            {
                HazardLevel.InconvenienceOnly => 10,
                HazardLevel.RiskOfInjury => 20,
                HazardLevel.NearSchoolOrHospital => 30,
                HazardLevel.BlocksTheRoad => 40,
                _ => 0
            };
        }

        private static int GetLocationPoints(
            LocationImportance? importance)
        {
            return importance switch
            {
                LocationImportance.OrdinaryResidentialArea => 5,
                LocationImportance.CommunityAccessRoute => 10,
                LocationImportance.FrequentlyUsedPublicRoadOrFacility => 15,
                LocationImportance.NearSchoolOrHospital => 20,
                LocationImportance.CriticalAccessRouteOrMajorPublicThoroughfare => 25,
                _ => 0
            };
        }

        private async Task<int> GetFrequencyPointsAsync(Report report)
        {
            // Count the original report and reports officially linked
            // to it through the duplicate relationship.
            var linkedReportIds = await _context.Reports
                .AsNoTracking()
                .Where(r => r.DuplicateOfReportId == report.Id)
                .Select(r => r.Id)
                .ToListAsync();

            int reportCount = 1 + linkedReportIds.Count;

            return reportCount switch
            {
                >= 7 => 20,
                >= 4 => 14,
                >= 2 => 8,
                _ => 0
            };
        }

        private static int GetWaitingTimePoints(Report report)
        {
            DateTime endDate = report.ResolvedAt ?? DateTime.UtcNow;

            int waitingDays = Math.Max(
                0,
                (endDate.Date - report.CreatedAt.Date).Days);

            return waitingDays switch
            {
                > 30 => 15,
                >= 15 => 12,
                >= 8 => 9,
                >= 3 => 5,
                _ => 0
            };
        }
    }
}