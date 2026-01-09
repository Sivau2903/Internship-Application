using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Internship.Models
{
    public class U2URequestListVM
    {
        public int U2UHeaderID { get; set; }

        public string UniversityName { get; set; }
        public string SchoolName { get; set; }

        public string Status { get; set; }

        public DateTime CreatedDate { get; set; }
        public string CourseNames { get; set; }
    }

}