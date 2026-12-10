
using FixTrack.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FixTrack.ViewModels
{
    public class PublicReportSearchViewModel
    {
        public string? SearchTerm { get; set; }

        public int? CategoryId { get; set; }

        public int? PurokZoneId { get; set; }

        public HazardLevel? HazardLevelFilter { get; set; }

        public IEnumerable<SelectListItem> Categories { get; set; }
            = new List<SelectListItem>();

        public IEnumerable<SelectListItem> PurokZones { get; set; }
            = new List<SelectListItem>();

        public IEnumerable<SelectListItem> HazardLevels { get; set; }
            = new List<SelectListItem>();

        public List<PublicReportItemViewModel> Reports { get; set; }
            = new();
    }

    public class PublicReportItemViewModel
    {
        public string TrackingNumber { get; set; } = string.Empty;

        public string CategoryName { get; set; } = string.Empty;

        public string? PurokZoneName { get; set; }

        public string LandmarkOrStreet { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string HazardLevelLabel { get; set; } = string.Empty;

        public string StatusLabel { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}
