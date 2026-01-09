using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Internship.Models
{
    public class ApplicationListViewModel
    {
        // filter inputs
        public int? FilterYear { get; set; }
        public string FilterDomain { get; set; }
        public string Status { get; set; }

        // Dropdown data
        public IEnumerable<int> AvailableYears { get; set; }
        public IEnumerable<string> AvailableDomains { get; set; }

        // Rows to display
        public IEnumerable<ApplicationRowViewModel> Applications { get; set; }
    }
}