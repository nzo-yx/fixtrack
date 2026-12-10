
using System.ComponentModel.DataAnnotations;

namespace FixTrack.Models
{
    public class ReportStatusLog
    {
        public int Id { get; set; }

        public int ReportId { get; set; }

        public Report Report { get; set; } = null!;

        [Required]
        public string ChangedByUserId { get; set; } = string.Empty;

        public ApplicationUser ChangedByUser { get; set; } = null!;

        [Required]
        [StringLength(100)]
        public string Action { get; set; } = string.Empty;

        [StringLength(50)]
        public string? OldValue { get; set; }

        [StringLength(50)]
        public string? NewValue { get; set; }

        [StringLength(1000)]
        public string? Remarks { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
