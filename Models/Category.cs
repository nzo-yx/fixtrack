
using System.ComponentModel.DataAnnotations;

namespace FixTrack.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required]
        [StringLength(80)]
        public string Name { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Description { get; set; }

        // Higher values indicate greater infrastructure risk.
        public int RiskWeight { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<Report> Reports { get; set; }
            = new List<Report>();
    }
}
