using Internship.Helper;
using Internship.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace Internship.Controllers
{
    public class AdminController : Controller
    {
        private readonly LMSEntities1 _db = new LMSEntities1();
        private readonly MailsmsHelper _mailSmsHelper = new MailsmsHelper();
        // GET: Admin

        // GET: Admin/Index
        public ActionResult Home()
        {
            // Session validation
            if (Session["Name"] == null)
                return RedirectToAction("Login", "Login");

            string adminName = Session["Name"].ToString();

            // Query base (use AsQueryable for flexibility)
            var applications = _db.InternshipApplications.AsQueryable();

            // Metrics
            int totalApplications = applications.Count();

            int selectedCount = applications
                .Count(a => a.IsSelected == true);   // change if column differs

            int todaycount = applications
                .Count(a => a.CreatedOn == DateTime.Today);

            //int domainCount = applications
            //    .Select(a => a.DomainId)               // OR DomainName
            //    .Distinct()
            //    .Count();

            // Build ViewModel
            var model = new AdminDashboardViewModel
            {
                AdminName = adminName,
                TotalApplications = totalApplications,
                SelectedCount = selectedCount,
                todaycount = todaycount,
                //DomainCount = domainCount
            };

            return View(model);
        }



        public async Task<ActionResult> Index(int? filterYear, string filterDomain, string Status = "Submitted")
        {
            var query = _db.InternshipApplications.AsQueryable();

            if (filterYear.HasValue)
                query = query.Where(a => a.CompletionYear == filterYear.Value);

            if (!string.IsNullOrWhiteSpace(filterDomain))
                query = query.Where(a => a.InternshipTrack == filterDomain);

            if (!string.IsNullOrWhiteSpace(Status))
                query = query.Where(a => a.Status == Status);

            var apps = await query
                
                .OrderByDescending(a => a.CGPA ?? decimal.MinValue)
                .Where(b=>b.Status == Status)
                .Select(a => new ApplicationRowViewModel
                {
                    Id = a.Id,
                    ApplicationNumber = a.ApplicationNumber,
                    CollegeName = a.CollegeName,
                    EnrollementNumber = a.EnrollementNumber,
                    FirstName = a.FirstName,
                    Email = a.Email,
                    MobileNumber = a.HomeNumber,
                    Status = a.Status,
                    Program = a.Program,
                    Branch = a.Branch,

                    CGPA = a.CGPA,
                    CompletionYear = a.CompletionYear,
                    InternshipTrack = a.InternshipTrack,

                    ResumeFileName = a.CvFileName,   // ✅ RESUME INCLUDED

                    IsSelected = a.IsSelected == true
                })
                .ToListAsync();

            var years = await _db.InternshipApplications
                .Select(a => a.CompletionYear)
                .Where(y => y.HasValue)
                .Distinct()
                .OrderByDescending(y => y)
                .ToListAsync();

            var domains = await _db.InternshipApplications
                .Select(a => a.InternshipTrack)
                .Where(d => !string.IsNullOrEmpty(d))
                .Distinct()
                .OrderBy(d => d)
                .ToListAsync();

            var vm = new ApplicationListViewModel
            {
                FilterYear = filterYear,
                FilterDomain = filterDomain,
                Status = Status,
                AvailableYears = years.Select(y => y.Value).ToList(),
                AvailableDomains = domains,

                Applications = apps
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateStatus(int id, string status, int? filterYear, string filterDomain)
        {
            var app = await _db.InternshipApplications.FindAsync(id);

            if (app == null)
            {
                TempData["ErrorMessage"] = "Application not found.";
                return RedirectToAction("Index", new { filterYear, filterDomain });
            }

            if (string.IsNullOrEmpty(status))
            {
                TempData["ErrorMessage"] = "Please select an action.";
                return RedirectToAction("Index", new { filterYear, filterDomain });
            }

            app.Status = status;
            app.IsSelected = status == "Selected";

            await _db.SaveChangesAsync();

            if (status == "Selected" )
            {
                var intern = _db.InternshipApplications
               .FirstOrDefault(s => s.Id == id);
                string toEmail = intern.Email;
                string subject = "Internship Selection Confirmation";
                string body = $@"
<html>
<body style='font-family:Segoe UI, Arial, sans-serif; font-size:14px; color:#000; line-height:1.6;'>

<p>Dear <strong>{intern.FirstName}</strong> with Application Number <strong>{intern.ApplicationNumber}<strong>,</p>

<p>
We are pleased to inform you that after careful review of your application, 
you have been <strong>selected for our Internship Program</strong>.
</p>



<p>
Our team will contact you shortly with further instructions regarding the onboarding process.
</p>



<br/>

<p>
Warm regards,<br/>
<strong>CIT Support Team</strong>
</p>

</body>
</html>";
                Debug.WriteLine($"[DEBUG] Sending email to: {toEmail}");

                try
                {
                    using (var message = new MailMessage())
                    {
                        message.From = new MailAddress("itsupport@icfaiuniversity.in");
                        message.To.Add(toEmail);
                        message.Subject = subject;
                        message.Body = body;
                        message.IsBodyHtml = true;

                        using (var smtp = new SmtpClient("smtp.gmail.com", 587))
                        {
                            smtp.Credentials = new NetworkCredential("itsupport@icfaiuniversity.in", "ygkdqeixozhlbryr");
                            smtp.EnableSsl = true;

                            smtp.Send(message);
                            Debug.WriteLine("[DEBUG] Email sent successfully.");
                        }
                    }
                }
                catch (Exception)
                {
                    TempData["Error"] = "Failed to send PO.";
                    return RedirectToAction("Index");
                }

            }

            TempData["SuccessMessage"] = $"Status updated to {status} for {app.FirstName}.";

            return RedirectToAction("Index", new { filterYear, filterDomain });
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _db.Dispose();
            }
            base.Dispose(disposing);
        }

        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";
            return View();

        }


    }
}