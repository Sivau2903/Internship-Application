using Internship.Helper;
using Internship.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace Internship.Controllers
{
    public class U2UController : Controller
    {
        private readonly ICFAISMSEntities db = new ICFAISMSEntities();
        private readonly MailsmsHelper _mailSmsHelper = new MailsmsHelper();
        // GET: U2U
        public ActionResult Index()
        {
            // Session validation
            if (Session["Name"] == null)
                return RedirectToAction("Login", "Home");

            string adminName = Session["Name"].ToString();

            // Query base (use AsQueryable for flexibility)

            var model = new AdminDashboardViewModel
            {
                AdminName = adminName,

            };

            return View(model);
        }

        [HttpGet]
        public ActionResult Apply()
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Home");

            string userId = Session["UserID"].ToString();

            using (var db = new ICFAISMSEntities())
            {

                var employee = db.tblEmployees.FirstOrDefault(e => e.UserID == userId);
                if (employee == null)
                    return RedirectToAction("Login", "Home");

                string employeeUniversityId = employee.UniversityID;


                var assignedCourses = db.tblFacultyCourseAssignments
                    .Where(f => f.FacultyID == userId)
                    .Select(f => new SelectListItem
                    {
                        Value = f.CourseID.ToString(),
                        Text = f.tblCourse.CourseName
                    })
                    .ToList();

                var model = new U2UVirtualTeachingViewModel
                {
                    UserID = userId,
                    CreatedDate = DateTime.Now,
                    Status = "Draft",
                    IsSubmitted = false,

                    MobileNumber = decimal.TryParse(employee.MobileNumber, out var num)
        ? num.ToString("0")
        : employee.MobileNumber?.Trim(),
                    EmailID = employee.Email,


                    Universities = db.tblUniversities
                        .Where(u => u.UniversityID != employeeUniversityId && u.UniversityName !="SYSTEM")
                        .Select(u => new SelectListItem
                        {
                            Value = u.UniversityID.ToString(),
                            Text = u.UniversityName
                        }).ToList(),


                    Schools = new List<SelectListItem>(),


                    FacultyAssignedCourses = assignedCourses
                };

                return View(model);
            }
        }


        [HttpGet]
        public JsonResult GetSchoolsByUniversity(string universityId)
        {
            Session["SelectedUniversityID"] = universityId;
            var schools = db.tblSchools
                .Where(s => s.UniversityID == universityId)
                .Select(s => new
                {
                    id = s.SchoolID,
                    name = s.SchoolName
                })
                .ToList();

            return Json(schools, JsonRequestBehavior.AllowGet);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(U2UVirtualTeachingViewModel model)
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Home");

            if (model.SelectedCourseIds == null || !model.SelectedCourseIds.Any())
            {
                ModelState.AddModelError("", "Please select at least one course.");
                return View("Apply", model);
            }

            using (var db = new ICFAISMSEntities())
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {

                    string userId = Session["UserID"].ToString();
                    string selectedUniversityId = Session["SelectedUniversityID"]?.ToString();
                    var header = new U2UVirtualTeaching
                    {
                        UserID = userId,
                        UniversityID = selectedUniversityId,
                        SchoolID = model.SchoolId,
                        MobileNumber = model.MobileNumber,
                        EmailID = model.EmailID,
                        IsSubmitted = true,
                        CreatedDate = DateTime.Now,
                        Status = "InProgress"
                    };

                    db.U2UVirtualTeaching.Add(header);
                    db.SaveChanges(); // REQUIRED to get U2UHeaderID

                    int headerId = header.U2UTeachingID;


                    foreach (var courseHours in model.CourseWeeklyHours)
                    {
                        var courseEntity = new U2UVirtualTeachingCourse
                        {
                            U2UHeaderID = headerId,
                            CourseID = courseHours.CourseId,

                            Monday = courseHours.Monday,
                            Tuesday = courseHours.Tuesday,
                            Wednesday = courseHours.Wednesday,
                            Thursday = courseHours.Thursday,
                            Friday = courseHours.Friday,
                            Saturday = courseHours.Saturday,
                            Sunday = courseHours.Sunday,
                            Mode = courseHours.Mode,

                            TotalWeeklyHours =
                                (courseHours.Monday ?? 0) +
                                (courseHours.Tuesday ?? 0) +
                                (courseHours.Wednesday ?? 0) +
                                (courseHours.Thursday ?? 0) +
                                (courseHours.Friday ?? 0) +
                                (courseHours.Saturday ?? 0) +
                                (courseHours.Sunday ?? 0),

                            CreatedDate = DateTime.Now
                        };

                        db.U2UVirtualTeachingCourse.Add(courseEntity);
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    TempData["Success"] = "U2U Virtual Teaching form Submitted successfully.";
                    return RedirectToAction("Apply");
                }

                catch (Exception)
                {
                    transaction.Rollback();
                    ModelState.AddModelError("", "Error while saving data. Please try again.");
                    return View("Apply", model);
                }
            }
        }

        [HttpGet]
        public ActionResult List(string status = "All")
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Home");

            string userId = Session["UserID"].ToString();

            using (var db = new ICFAISMSEntities())
            {
                var query = db.U2UVirtualTeaching
                    .Where(h => h.UserID == userId);



                if (!string.IsNullOrEmpty(status) && status != "All")
                {
                    query = query.Where(h => h.Status == status);
                }

                var model = query
                    .OrderByDescending(h => h.CreatedDate)
                    .Select(h => new U2URequestListVM
                    {
                        U2UHeaderID = h.U2UTeachingID,
                        UniversityName = h.tblUniversity.UniversityName,
                        SchoolName = h.tblSchool.SchoolName,
                        Status = h.Status,
                        CreatedDate = h.CreatedDate,

                    })
                    .ToList();

                ViewBag.SelectedStatus = status;

                return View(model);
            }
        }

        [HttpGet]
        public ActionResult ViewCourses(int id)
        {
            if (Session["UserID"] == null)
                return new HttpStatusCodeResult(401);

            string userId = Session["UserID"].ToString();

            using (var db = new ICFAISMSEntities())
            {
                // Validate header belongs to logged-in user
                var headerExists = db.U2UVirtualTeaching
                    .Any(h => h.U2UTeachingID == id && h.UserID == userId);

                if (!headerExists)
                    return HttpNotFound();

                var model = db.U2UVirtualTeachingCourse
                    .Where(c => c.U2UHeaderID == id)
                    .Select(c => new U2UCoursesVM
                    {
                        CourseName = c.tblCourse.CourseName,

                        Monday = c.Monday,
                        Tuesday = c.Tuesday,
                        Wednesday = c.Wednesday,
                        Thursday = c.Thursday,
                        Friday = c.Friday,
                        Saturday = c.Saturday,
                        Sunday = c.Sunday,

                        TotalWeeklyHours = (decimal)c.TotalWeeklyHours
                    })
                    .ToList();

                return PartialView("_ViewCoursesPartial", model);
            }
        }
        [HttpPost]
        public async Task<JsonResult> RequestOtp(string mobile)
        {
            var result = await _mailSmsHelper.RequestOtp(mobile);

            if (result)
            {
                return Json(new { success = true });
            }

            return Json(new { success = false, message = "Failed to send OTP." });
        }

        public async Task<ActionResult> Verify(string mobile, string otp)
        {
            var result = await _mailSmsHelper.Verify(mobile, otp);
          
            if (result)
            {
                return Json(new { success = true });
            }

            return Json(new { success = false, message = "Invalid OTP." });
            //return Json(new { success = true, message = "OTP verified successfully." });
            //return Json(new { success = false, message = "Invalid OTP." });
        }
    }
}