
using FixTrack.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FixTrack.Models
{
    public class Report
    {
        public int Id { get; set; }

        [Required]
        [StringLength(30)]
        public string TrackingNumber { get; set; } = string.Empty;

        [Required]
        public string ResidentId { get; set; } = string.Empty;

        public ApplicationUser Resident { get; set; } = null!;

        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;

        public int? PurokZoneId { get; set; }
        public PurokZone? PurokZone { get; set; }

        [Required]
        [StringLength(200)]
        public string LandmarkOrStreet { get; set; } = string.Empty;

        [Range(-90, 90)]
        public double? Latitude { get; set; }

        [Range(-180, 180)]
        public double? Longitude { get; set; }

        [Required]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        // Resident's original hazard assessment.
        public HazardLevel HazardLevel { get; set; }

        // Maintenance personnel's recommended hazard assessment.
        public HazardLevel? RecommendedHazardLevel { get; set; }

        // Official's confirmed hazard assessment.
        public HazardLevel? ConfirmedHazardLevel { get; set; }

        // Official's classification of the affected location.
        public LocationImportance? LocationImportance { get; set; }

        // Maintenance inspection information.
        [StringLength(2000)]
        public string? VerificationFindings { get; set; }

        public string? VerifiedByUserId { get; set; }

        public DateTime? VerifiedAt { get; set; }

        [MaxLength(2000)]
        public string? OfficialReviewNotes { get; set; }

        public string? OfficialReviewEditedByUserId { get; set; }

        public DateTime? OfficialReviewEditedAt { get; set; }

        // Official confirmation information.
        public string? HazardLevelConfirmedByUserId { get; set; }

        public DateTime? HazardLevelConfirmedAt { get; set; }

        // Repair completion submission by maintenance.
        [StringLength(2000)]
        public string? CompletionNotes { get; set; }

        public string? CompletionSubmittedByUserId { get; set; }

        public DateTime? CompletionSubmittedAt { get; set; }

        // Official review of submitted repair completion.
        [StringLength(2000)]
        public string? ResolutionReviewNotes { get; set; }

        public string? ResolutionReviewedByUserId { get; set; }

        public DateTime? ResolutionReviewedAt { get; set; }

        public ReportStatus Status { get; set; }
            = ReportStatus.Submitted;

        // Priority assessment.
        public int PriorityScore { get; set; }

        public PriorityLevel CalculatedPriority { get; set; }
            = PriorityLevel.Low;

        public PriorityLevel? OverridePriority { get; set; }

        [StringLength(500)]
        public string? OverrideReason { get; set; }

        public string? OverrideByUserId { get; set; }

        public ApplicationUser? OverrideByUser { get; set; }

        public DateTime? OverrideAt { get; set; }

        // Maintenance assignment.
        public string? AssignedToUserId { get; set; }

        public ApplicationUser? AssignedToUser { get; set; }

        // Duplicate report relationship.
        public int? DuplicateOfReportId { get; set; }

        public Report? DuplicateOfReport { get; set; }

        public ICollection<Report> DuplicateReports { get; set; }
            = new List<Report>();

        // Report history and evidence.
        public ICollection<ReportStatusLog> StatusLogs { get; set; }
            = new List<ReportStatusLog>();

        public ICollection<ReportPhoto> Photos { get; set; }
            = new List<ReportPhoto>();

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ResolvedAt { get; set; }

        [NotMapped]
        public PriorityLevel EffectivePriority =>
            OverridePriority ?? CalculatedPriority;
    }
}
