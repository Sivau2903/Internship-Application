using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Internship.Models
{
    public class AdminDashboardViewModel
    {
        public string AdminName { get; set; }
        public int TotalApplications { get; set; }
        public int SelectedCount { get; set; }
        public int DomainCount { get; set; }
        public int todaycount { get;  set; }
    }
}