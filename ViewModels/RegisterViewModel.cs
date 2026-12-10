
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FixTrack.ViewModels
{
    public class RegisterViewModel
    {
        // ==========================================
        // PERSONAL INFORMATION
        // ==========================================

        [Required(ErrorMessage = "First name is required.")]
        [StringLength(50, ErrorMessage = "First name cannot exceed 50 characters.")]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;


        [StringLength(5, ErrorMessage = "Middle initial cannot exceed 5 characters.")]
        [RegularExpression(
            @"^[A-Za-z]\.?$",
            ErrorMessage = "Enter a valid middle initial.")]
        [Display(Name = "Middle Initial (optional)")]
        public string? MiddleInitial { get; set; }


        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(50, ErrorMessage = "Last name cannot exceed 50 characters.")]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;


        // ==========================================
        // FULL NAME (DISPLAY ONLY)
        // ==========================================

        [NotMapped]
        public string FullName =>
            string.IsNullOrWhiteSpace(MiddleInitial)
                ? $"{FirstName} {LastName}".Trim()
                : $"{FirstName} {MiddleInitial} {LastName}".Trim();


        // ==========================================
        // ACCOUNT INFORMATION
        // ==========================================

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(256)]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;


        // ==========================================
        // CONTACT INFORMATION
        // ==========================================

        [Phone(ErrorMessage = "Enter a valid contact number.")]
        [StringLength(20)]
        [Display(Name = "Contact Number (optional)")]
        public string? ContactNumber { get; set; }


        // ==========================================
        // LOCATION INFORMATION
        // ==========================================

        // Optional because some barangays
        // do not have Puroks or Zones.

        [Display(Name = "Purok / Zone (optional)")]
        public int? PurokZoneId { get; set; }


        // ==========================================
        // PASSWORD INFORMATION
        // ==========================================

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 8,
            ErrorMessage = "Password must be at least 8 characters.")]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;


        [Required(ErrorMessage = "Please confirm your password.")]
        [DataType(DataType.Password)]
        [Compare("Password",
            ErrorMessage = "Passwords do not match.")]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = string.Empty;


        // ==========================================
        // PUROK / ZONE DROPDOWN
        // ==========================================

        public IEnumerable<SelectListItem> PurokZones { get; set; }
            = new List<SelectListItem>();
    }
}
