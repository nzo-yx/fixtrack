
using System.ComponentModel.DataAnnotations;

namespace FixTrack.Models
{
    public class ReportPhoto
    {
        public int Id { get; set; }

        public int ReportId { get; set; }

        public Report Report { get; set; } = null!;

        [Required]
        [StringLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string FilePath { get; set; } = string.Empty;

        [StringLength(100)]
        public string? ContentType { get; set; }

        public long FileSize { get; set; }

        // Identifies whether this is evidence or an after-repair photo.
        public bool IsAfterRepair { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public string UploadedByUserId { get; set; } = string.Empty;
    }
}
