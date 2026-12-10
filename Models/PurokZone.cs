
using System.ComponentModel.DataAnnotations;

namespace FixTrack.Models
{
    public class PurokZone
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<Report> Reports { get; set; }
            = new List<Report>();

        public ICollection<ApplicationUser> Users { get; set; }
            = new List<ApplicationUser>();
    }
}
