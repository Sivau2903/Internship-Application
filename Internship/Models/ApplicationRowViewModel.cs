using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Internship.Models
{
    public class ApplicationRowViewModel
    {

        public int Id { get; set; }
        public string FirstName { get; set; }
        public string Email { get; set; }
        public string CollegeName { get; set; }
        public decimal? CGPA { get; set; }   // nullable
        public bool? IsSelected { get; set; }
        public int? CompletionYear { get; set; }
        public string InternshipTrack { get; set; }
        public string EnrollementNumber { get;  set; }
        public string MobileNumber { get;  set; }
        public string Program { get;  set; }
        public string Branch { get; set; }
        public string ApplicationNumber { get; set;}
        public string ResumeFileName { get;  set; }
        public string Status { get;  set; }
    }


}