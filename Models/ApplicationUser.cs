
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FixTrack.Models
{
    public class ApplicationUser : IdentityUser
    {
        // ==========================================
        // PERSONAL INFORMATION
        // ==========================================

        [Required(ErrorMessage = "First name is required.")]
        [StringLength(50)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [StringLength(5)]
        [RegularExpression(
            @"^[A-Za-z]\.?$",
            ErrorMessage = "Enter a valid middle initial.")]
        [Display(Name = "Middle Initial")]
        public string? MiddleInitial { get; set; }

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(50)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;


        // ==========================================
        // FULL NAME (COMPUTED PROPERTY)
        // ==========================================

        [NotMapped]
        public string FullName
        {
            get
            {
                if (string.IsNullOrWhiteSpace(MiddleInitial))
                {
                    return $"{FirstName} {LastName}".Trim();
                }

                return $"{FirstName} {MiddleInitial} {LastName}".Trim();
            }


            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    FirstName = string.Empty;
                    MiddleInitial = null;
                    LastName = string.Empty;
                    return;
                }

                var parts = value.Trim().Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries);

                FirstName = parts[0];

                LastName = parts.Length > 1
                    ? parts[^1]
                    : string.Empty;

                MiddleInitial = parts.Length > 2
                    ? $"{parts[1][0]}."
                    : null;
            }
        }


        // ==========================================
        // CONTACT INFORMATION
        // ==========================================

        [Phone]
        [StringLength(20)]
        [Display(Name = "Contact Number")]
        public string? ContactNumber { get; set; }


        // ==========================================
        // LOCATION INFORMATION
        // ==========================================



        public int? PurokZoneId { get; set; }

        public PurokZone? PurokZone { get; set; }


        // ==========================================
        // ACCOUNT MANAGEMENT
        // ==========================================



        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;


        // ==========================================
        // REPORT RELATIONSHIPS
        // ==========================================


        public ICollection<Report> SubmittedReports { get; set; }
            = new List<Report>();



        public ICollection<Report> AssignedReports { get; set; }
            = new List<Report>();



        public ICollection<ReportStatusLog> StatusLogs { get; set; }
            = new List<ReportStatusLog>();
    }
}
