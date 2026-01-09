using Internship.Helper;
using Internship.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity.Infrastructure;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Web;
using System.Web.Configuration;
using System.Web.Mvc;
using static System.Net.WebRequestMethods;

public class InternController : Controller
{
    private readonly LMSEntities1 _db = new LMSEntities1();
    private readonly ICFAISMSEntities db = new ICFAISMSEntities();
    private readonly MailsmsHelper _mailSmsHelper = new MailsmsHelper();
    // ========== GET: Internship Application (Single Step) ==========
    [HttpGet]
    public ActionResult Step1()
    {
        var model = new InternshipApplicationViewModel();

        PopulateDropdowns(model);

        return View(model);
    }

    private void PopulateDropdowns(InternshipApplicationViewModel model)
    {
        model.States = db.tblStates
            .Select(s => new SelectListItem
            {
                Value = s.StateID.ToString(),
                Text = s.StateName
            }).ToList();

        model.University = db.tblUniversities
            .Where(u => u.UniversityName != "SYSTEM")
            .Select(u => new SelectListItem
            {
                Value = u.UniversityID.ToString(),
                Text = u.UniversityName
            }).ToList();

        model.Programs = db.tblProgramMasters
            .Select(p => new SelectListItem
            {
                Value = p.ProgramMasterID.ToString(),
                Text = p.ProgramName
            }).ToList();

        model.Branches = new List<SelectListItem>();
        model.Specializations = new List<SelectListItem>();
    }


    public JsonResult GetBranches(int programId)
    {
        var data = db.tblBranches
            .Where(b => b.ProgramID == programId)
            .Select(b => new
            {
                id = b.BranchID,
                name = b.BranchName       // USER SEES ONLY THIS
            }).ToList();

        return Json(data, JsonRequestBehavior.AllowGet);
    }

    public JsonResult GetSpecializations(int branchId)
    {
        var data = db.tblSpecializations
            .Where(s => s.BranchID == branchId)
            .Select(s => new
            {
                id = s.SpecializationID,
                name = s.SpecializationName
            }).ToList();

        return Json(data, JsonRequestBehavior.AllowGet);
    }


    // ========== POST: Internship Application (Single Step) ==========
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult> Step1(InternshipApplicationViewModel model)
    {
        // 1. OTP validation (non-bypassable)
        if (model.IsOtpVerified != true)
        {
            ModelState.AddModelError("", "Please verify your mobile number before submitting the application.");
            return View(model);
        }

        if (model.CvFile == null)
        {
            ModelState.AddModelError("CvFile", "Resume is required.");
            return View(model);
        }

        if (model.CvFile.ContentType != "application/pdf")
        {
            ModelState.AddModelError("CvFile", "Only PDF files are allowed.");
            return View(model);
        }

        if (model.CvFile.ContentLength > 5 * 1024 * 1024)
        {
            ModelState.AddModelError("CvFile", "File size must not exceed 5 MB.");
            return View(model);
        }

        var state = db.tblStates.FirstOrDefault(s => s.StateID == model.StateID)?.StateName;
        var university = db.tblUniversities.FirstOrDefault(u => u.UniversityID == model.UniversityID)?.UniversityName;
        string appno = InternAlreadyExists(model);
        if (!string.IsNullOrEmpty(appno))
        {
            ModelState.AddModelError("Email", "The Mobile Number/Enrollment Number/Email already exists with Application Number " + appno);
            return View(model);
        }

        try
        {
            
            var entity = new InternshipApplication
            {
                FirstName = model.FirstName,
                LastName = model.LastName,
                Gender = model.Gender,
                BirthDate = model.BirthDate,
                Email = model.Email,
                HomeNumber = model.HomeNumber,

                PermStreet1 = model.PermStreet1,
                PermStreet2 = model.PermStreet2,
                PermCity = model.PermCity,
                PermState = state,
                PermPostal = model.PermPostal,

                CollegeName = model.CollegeName,
                CompletionYear = model.CompletionYear,
                CGPA = (decimal?)model.CGPA,
                UniversityMentor = model.UniversityMentor,
                InternshipTrack = model.InternshipTrack,
                WhyThisInternship = model.WhyThisInternship,

                Status = "Submitted",
                Program = model.Program,
                Branch = model.Branch,
                Specialization = model.Specialization,
                EnrollementNumber = model.EnrollementNumber,
                CreatedOn = DateTime.Now
            };

            _db.InternshipApplications.Add(entity);
            await _db.SaveChangesAsync();

            // 5. Generate application number
            string applicationNumber = "APP" + entity.Id.ToString("D6");
            entity.ApplicationNumber = applicationNumber;

            // 6. Save resume
            string cvFileName = SaveUploadedFile(model.CvFile, "CVs", applicationNumber);
            entity.CvFileName = cvFileName;

            await _db.SaveChangesAsync();

            string toEmail = model.Email;
            string subject = "Internship Application Submission";
            string body = $@"
<html>
<body style='font-family:Segoe UI; font-size:14px; line-height:1.6;'>
<p>Dear <strong>{entity.FirstName}</strong>,</p>
<p>Your Application Number is <strong>{entity.ApplicationNumber}</strong></p>

<p>We are pleased to confirm that your internship application has been successfully submitted.</p>

<p>Our team will contact you shortly with further updates.</p>

<p style='font-weight:bold;'>Thank you for your interest.</p>

<p>Warm regards,<br/><strong>CIT Support Team</strong></p>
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
                return RedirectToAction("Step1");
            }

            TempData["SuccessMessage"] = "Your internship application has been submitted successfully.";
            TempData["ApplicationNumber"] = applicationNumber;

            return RedirectToAction("Success");
        }
        catch (DbUpdateException ex)
        {
            if (ex.InnerException?.InnerException?.Message.Contains("UQ_InternshipApplications_Email") == true)
            {
                ModelState.AddModelError("Email", "This email address has already been used to apply.");
                return View(model);
            }

            throw;
        }
    }

    public string InternAlreadyExists(InternshipApplicationViewModel model)
    {
        //var program = db.tblProgramMasters.FirstOrDefault(p => p.ProgramMasterID == model.ProgramId)?.ProgramName;
        //var branch = db.tblBranches.FirstOrDefault(b => b.BranchID == model.BranchId)?.BranchName;
        //var specialization = db.tblSpecializations.FirstOrDefault(s => s.SpecializationID == model.SpecializationId)?.SpecializationName;
        if (_db.InternshipApplications.Any(x => x.Email == model.Email || x.HomeNumber == model.HomeNumber || x.EnrollementNumber == model.EnrollementNumber))
        {
            return _db.InternshipApplications.Where(x => x.Email == model.Email || x.HomeNumber == x.HomeNumber || x.EnrollementNumber == model.EnrollementNumber).FirstOrDefault().ApplicationNumber;
        }
        return "";
    }
    [HttpPost]
    public JsonResult IsInternExists(InternshipApplicationViewModel model)
    {
        string appno = InternAlreadyExists(model);
        if (!string .IsNullOrEmpty(appno))
            return Json(appno);

        return Json("");
    }

    // ========== FILE SAVE HELPER ==========
    private string SaveUploadedFile(HttpPostedFileBase file, string folder, string applicationNumber)
    {
        if (file == null || file.ContentLength <= 0)
            return null;

        // Example: ~/Uploads/CVs/APP000001/
        var uploadsFolder = Server.MapPath($"~/Uploads/{folder}");

        if (!Directory.Exists(uploadsFolder))
            Directory.CreateDirectory(uploadsFolder);

        string extension = Path.GetExtension(file.FileName);
        string fileName = applicationNumber + extension; // APP000001.pdf etc.

        string fullPath = Path.Combine(uploadsFolder, fileName);
        file.SaveAs(fullPath);

        // We store just the file name; folder structure is known by convention
        return fileName;
    }

    // ========== SUCCESS VIEW ==========
    public ActionResult Success()
    {
        ViewBag.Message = TempData["SuccessMessage"] ?? "Application submitted successfully.";
        ViewBag.ApplicationNumber = TempData["ApplicationNumber"];
        return View();
    }


}
