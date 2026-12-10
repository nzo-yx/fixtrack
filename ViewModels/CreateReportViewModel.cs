
using FixTrack.Models.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace FixTrack.ViewModels
{
    public class CreateReportViewModel
    {
        [Required(ErrorMessage = "Please select a report category.")]
        [Display(Name = "Concern Category")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Please select the hazard level.")]
        [Display(Name = "Hazard Level")]
        public HazardLevel HazardLevel { get; set; }

        [Display(Name = "Purok / Zone (Optional)")]
        public int? PurokZoneId { get; set; }

        [Required(ErrorMessage = "Please enter a street or landmark.")]
        [StringLength(200, ErrorMessage = "Location cannot exceed 200 characters.")]
        [Display(Name = "Street / Landmark")]
        public string LandmarkOrStreet { get; set; } = string.Empty;
        [Required(ErrorMessage = "Please pin the location of the concern on the map.")]
        [Range(-90, 90, ErrorMessage = "Please select a valid latitude.")]
        public double? Latitude { get; set; }

        [Required(ErrorMessage = "Please pin the location of the concern on the map.")]
        [Range(-180, 180, ErrorMessage = "Please select a valid longitude.")]
        public double? Longitude { get; set; }  

        [Required(ErrorMessage = "Please describe the infrastructure concern.")]
        [StringLength(2000, MinimumLength = 10,
            ErrorMessage = "Description must be between 10 and 2000 characters.")]  
        [Display(Name = "Description of Concern")]
        public string Description { get; set; } = string.Empty;

        [Display(Name = "Evidence Photos (Optional)")]
        public List<IFormFile>? Photos { get; set; }
        public List<int> RemovePhotoIds { get; set; } = new();

        // Dropdown options
        public IEnumerable<SelectListItem> Categories { get; set; }
            = new List<SelectListItem>();

        public IEnumerable<SelectListItem> PurokZones { get; set; }
            = new List<SelectListItem>();
    }
}
