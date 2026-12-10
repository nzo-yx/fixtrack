using System.ComponentModel.DataAnnotations;
using FixTrack.Models.Enums;

namespace FixTrack.ViewModels
{
    public class EditOfficialReviewViewModel
    {
        [Required]
        public int ReportId { get; set; }

        [StringLength(2000, ErrorMessage = "Review notes cannot exceed 2000 characters.")]
        public string? OfficialReviewNotes { get; set; }

        [Required(ErrorMessage = "Please select a review decision.")]
        public string Decision { get; set; } = "UnderReview";

        public string? AssignedToUserId { get; set; }

        public int? DuplicateOfReportId { get; set; }

        // Official's classification of the affected location.
        public LocationImportance? LocationImportance { get; set; }

        [Required(ErrorMessage = "Please explain why this review is being changed.")]
        [StringLength(1000, ErrorMessage = "The reason cannot exceed 1000 characters.")]
        public string ChangeReason { get; set; } = string.Empty;
    }
}