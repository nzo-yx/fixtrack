
using System.ComponentModel.DataAnnotations;
using FixTrack.Models.Enums;

namespace FixTrack.ViewModels
{
    public class OfficialReviewViewModel
    {
        [Required]
        public int ReportId { get; set; }

        [Required(ErrorMessage = "Please select a review decision.")]
        public string Decision { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Remarks cannot exceed 1000 characters.")]
        public string? Remarks { get; set; }

        public int? DuplicateOfReportId { get; set; }
    }
}
