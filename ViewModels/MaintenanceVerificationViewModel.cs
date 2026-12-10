
using FixTrack.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace FixTrack.ViewModels
{
    public class MaintenanceVerificationViewModel
    {
        [Required]
        public int ReportId { get; set; }

        [Required(ErrorMessage = "Please select the recommended hazard level.")]
        public HazardLevel? RecommendedHazardLevel { get; set; }

        [Required(ErrorMessage = "Please provide your inspection findings.")]
        [StringLength(2000, ErrorMessage = "Inspection findings cannot exceed 2000 characters.")]
        public string VerificationFindings { get; set; } = string.Empty;
    }
}
