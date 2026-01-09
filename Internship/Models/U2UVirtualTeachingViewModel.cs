using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace Internship.Models
{
    public class U2UVirtualTeachingViewModel
    {
        public string UserID { get; set; }

        public U2UVirtualTeachingViewModel()
        {
            Universities = new List<SelectListItem>();
            Schools = new List<SelectListItem>();
            FacultyAssignedCourses = new List<SelectListItem>();
        }

        [Required]
        public int? SelectedUniversityId { get; set; }
        public List<SelectListItem> Universities { get; set; }

        [Required]
        public int SchoolId { get; set; }
        public List<SelectListItem> Schools { get; set; }

        [Required]
        public string ProgramLevelId { get; set; }
        public List<SelectListItem> ProgramLevels { get; set; }

        [Required]
        public string ProgramId { get; set; }
        public List<SelectListItem> Programs { get; set; }

        [Required]
        public string CourseId { get; set; }
        public List<SelectListItem> Courses { get; set; }

        /* ================= WEEKLY HOURS ================= */

        public decimal? Monday { get; set; }
        public decimal? Tuesday { get; set; }
        public decimal? Wednesday { get; set; }
        public decimal? Thursday { get; set; }
        public decimal? Friday { get; set; }
        public decimal? Saturday { get; set; }
        public decimal? Sunday { get; set; }

        /* ================= CONTACT ================= */

        public string MobileNumber { get; set; }
        public string EmailID { get; set; }

        public string Mode { get; set; }

        public bool IsSubmitted { get; set; }
        public string Status { get; set; }
        public DateTime CreatedDate { get; set; }
      
        public List<SelectListItem> FacultyAssignedCourses { get; set; }


        public List<int> SelectedCourseIds { get; set; }

   public int EnteredOTP { get; set; }
        public List<CourseWeeklyHoursVM> CourseWeeklyHours { get; set; }

    }
}