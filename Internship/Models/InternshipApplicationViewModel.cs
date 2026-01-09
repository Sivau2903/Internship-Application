using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace Internship.Models
{
    public class InternshipApplicationViewModel
    {
        [Required]
        [Display(Name = "First Name")]
        public string FirstName { get; set; }

        [Required]
        [Display(Name = "Last Name")]
        public string LastName { get; set; }

        public bool IsOtpVerified { get; set; }

        [Required]
        public string Gender { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Birth Date")]
        public DateTime? BirthDate { get; set; }


        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [Display(Name = "Home Number")]
        public string HomeNumber { get; set; }



        // Permanent Address
        [Required]
        [Display(Name = "Street Address")]
        public string PermStreet1 { get; set; }

        [Display(Name = "Street Address Line 2")]
        public string PermStreet2 { get; set; }

        [Required]
        public string PermCity { get; set; }

        [Required]
        [Display(Name = "State / Province")]
        public string PermState { get; set; }

        [Required]
        [Display(Name = "Postal / Zip Code")]
        public string PermPostal { get; set; }

        [Required]
        public string PermCountry { get; set; }

        [Required]
        [Display(Name = "Authorized to work in the United States?")]
        public string AuthorizedUS { get; set; }

        // ===== EDUCATION =====
        [Required]
        [Display(Name = "Name of College")]
        public string CollegeName { get; set; }

        [Required]
        [Display(Name = "Name of College Mentor")]
        public string UniversityMentor { get; set; }

        [Required]
        [Display(Name = "Completion Year")]
        public int CompletionYear { get; set; }

        // ===== PREVIOUS INTERNSHIPS =====
        public string Intern1Place { get; set; }
        public string Duration { get; set; }
        public string Intern1Title { get; set; }



        // Files (Second Page)
        [Display(Name = "Attach Your CV")]
        public HttpPostedFileBase CvFile { get; set; }

        [Display(Name = "Attach Cover Letter")]
        public HttpPostedFileBase CoverLetterFile { get; set; }

        // ===== REFERENCES =====
        [Required]
        public string Ref1FirstName { get; set; }

        [Required]
        public string Ref1LastName { get; set; }

        [Required]
        public string Ref1Relationship { get; set; }

     

        [Required(ErrorMessage = "Please provide your reason for applying for this internship.")]
        public string WhyThisInternship { get; set; }
        [Required]
        public string ModeOfInternship { get; set; }
        [Required(ErrorMessage = "Please select an option")]
        public bool? HasPreviousInternship { get; set; }

        [Required]
        public double  CGPA { get; set; }
        public string InternshipTrack { get;  set; }

        public string VerificationMode { get; set; }   
        public string OTP { get; set; }
        public string EnteredOTP { get; set; }
        public string EnrollementNumber { get; set; }
        public string Branch { get; set; }
        public string Program { get; set; }
        public string Specialization { get; set; }

        public IEnumerable<SelectListItem> University { get; set; }

        public IEnumerable<SelectListItem> States { get; set; }
        public IEnumerable<SelectListItem> Programs { get; set; }
        public IEnumerable<SelectListItem> Branches { get; set; }
        public IEnumerable<SelectListItem> Specializations { get; set; }

        public string UniversityID { get; set; }
        public int? StateID { get; set; }
        //public int? ProgramId { get; set; }
        //public int? BranchId { get; set; }
        //public int? SpecializationId { get; set; }

    }
}