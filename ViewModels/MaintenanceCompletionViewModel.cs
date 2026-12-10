
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace FixTrack.ViewModels
{
    public class MaintenanceCompletionViewModel
    {
        public int ReportId { get; set; }

        [Required(ErrorMessage = "Please describe the repair work completed.")]
        [StringLength(2000, ErrorMessage = "Completion notes cannot exceed 2000 characters.")]
        [Display(Name = "Repair Completion Notes")]
        public string CompletionNotes { get; set; } = string.Empty;

        [Display(Name = "After-Repair Photos")]
        public List<IFormFile> Photos { get; set; } = new();
    }
}
