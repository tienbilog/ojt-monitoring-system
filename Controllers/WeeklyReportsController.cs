using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

// TEMPORARY VERSION: uses hard-coded lists instead of the database (MS-008).
// Three kinds of users use this controller, so every action has its own role:
//   Student     -> Index, Create, Edit   (their own reports only)
//   Supervisor  -> Reviews, Review       (assigned students only)
//   Coordinator -> All, Details          (read-only)
// After Sync 1:
//   - get the user with User.GetUserId() instead of the fake values below
//   - replace the static lists with ApplicationDbContext
public class WeeklyReportsController : Controller
{
    // ---------- Sample data ----------

    // Pretend the logged-in student is Maria, who has placement 1.
    private const int CurrentStudentPlacementId = 1;

    // Pretend the logged-in supervisor is assigned to placements 1 and 2.
    private static List<int> _supervisorPlacementIds = new List<int> { 1, 2 };

    // placement id -> student name / company name
    private static Dictionary<int, string> _studentNames = new Dictionary<int, string>
    {
        { 1, "Maria Santos" },
        { 2, "Juan Dela Cruz" }
    };

    private static Dictionary<int, string> _companyNames = new Dictionary<int, string>
    {
        { 1, "Acme Software" },
        { 2, "Bright Logistics" }
    };

    private static List<WeeklyReportViewModel> _reports = new List<WeeklyReportViewModel>
    {
        new WeeklyReportViewModel
        {
            ReportId = 1, PlacementId = 1, WeekStartDate = new DateTime(2026, 11, 30),
            Summary = "Set up the project and fixed three small bugs.",
            LearningsAndChallenges = "Learned how to use Git branches.",
            SupervisorComment = "Good start. Keep your commits small.",
            SubmittedAt = new DateTime(2026, 12, 4, 16, 30, 0)
        },
        new WeeklyReportViewModel
        {
            ReportId = 2, PlacementId = 1, WeekStartDate = new DateTime(2026, 12, 7),
            Summary = "Built the login form and wrote basic tests.",
            LearningsAndChallenges = "Validation was confusing at first.",
            SubmittedAt = new DateTime(2026, 12, 11, 17, 0, 0)
        },
        new WeeklyReportViewModel
        {
            ReportId = 3, PlacementId = 2, WeekStartDate = new DateTime(2026, 12, 7),
            Summary = "Helped sort and label warehouse deliveries.",
            SubmittedAt = new DateTime(2026, 12, 11, 15, 45, 0)
        }
    };

    // =====================================================
    // STUDENT
    // =====================================================

    // GET /WeeklyReports  -> my reports
    [Authorize(Roles = Roles.Student)]
    public IActionResult Index()
    {
        List<WeeklyReportViewModel> myReports = _reports
            .Where(r => r.PlacementId == CurrentStudentPlacementId)
            .OrderByDescending(r => r.WeekStartDate)
            .ToList();

        return View(myReports);
    }

    // GET /WeeklyReports/Create  -> empty form
    [Authorize(Roles = Roles.Student)]
    public IActionResult Create()
    {
        WeeklyReportViewModel model = new WeeklyReportViewModel();

        // Suggest this week's Monday
        DateTime today = DateTime.Today;
        int daysSinceMonday = ((int)today.DayOfWeek + 6) % 7;
        model.WeekStartDate = today.AddDays(-daysSinceMonday);

        return View(model);
    }

    // POST /WeeklyReports/Create  -> form submitted
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Student)]
    public IActionResult Create(WeeklyReportViewModel model)
    {
        if (!model.IsMonday())
        {
            ModelState.AddModelError("WeekStartDate", "Week start must be a Monday.");
        }

        // One report per placement per week
        bool alreadyExists = _reports.Any(r => r.PlacementId == CurrentStudentPlacementId
                                               && r.WeekStartDate.Date == model.WeekStartDate.Date);
        if (alreadyExists)
        {
            ModelState.AddModelError("WeekStartDate", "A report for this week was already submitted.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Set these on the server. Never trust them from the form.
        model.ReportId = _reports.Max(r => r.ReportId) + 1;
        model.PlacementId = CurrentStudentPlacementId;
        model.SupervisorComment = null;
        model.SubmittedAt = DateTime.Now;

        _reports.Add(model);
        return RedirectToAction("Index");
    }

    // GET /WeeklyReports/Edit/2  -> form filled in
    [Authorize(Roles = Roles.Student)]
    public IActionResult Edit(int id)
    {
        WeeklyReportViewModel? report = _reports.FirstOrDefault(r => r.ReportId == id);
        if (report == null)
        {
            return NotFound();
        }

        // Ownership: students can only open their own reports
        if (report.PlacementId != CurrentStudentPlacementId)
        {
            return Forbid();
        }

        // Once the supervisor has commented, the student cannot edit
        if (report.IsLocked())
        {
            return Forbid();
        }

        return View(report);
    }

    // POST /WeeklyReports/Edit  -> form submitted
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Student)]
    public IActionResult Edit(WeeklyReportViewModel model)
    {
        WeeklyReportViewModel? existing = _reports.FirstOrDefault(r => r.ReportId == model.ReportId);
        if (existing == null)
        {
            return NotFound();
        }

        if (existing.PlacementId != CurrentStudentPlacementId)
        {
            return Forbid();
        }

        if (existing.IsLocked())
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.WeekStartDate = existing.WeekStartDate;   // not editable, so reload it
            return View(model);
        }

        // Only these two fields can be changed by the student
        existing.Summary = model.Summary;
        existing.LearningsAndChallenges = model.LearningsAndChallenges;

        return RedirectToAction("Index");
    }

    // =====================================================
    // SUPERVISOR
    // =====================================================

    // GET /WeeklyReports/Reviews  -> reports of my students
    [Authorize(Roles = Roles.Supervisor)]
    public IActionResult Reviews()
    {
        List<WeeklyReportViewModel> reports = _reports
            .Where(r => _supervisorPlacementIds.Contains(r.PlacementId))
            .ToList();

        return View(BuildRows(reports));
    }

    // GET /WeeklyReports/Review/3  -> comment form
    [Authorize(Roles = Roles.Supervisor)]
    public IActionResult Review(int id)
    {
        WeeklyReportViewModel? report = _reports.FirstOrDefault(r => r.ReportId == id);
        if (report == null)
        {
            return NotFound();
        }

        // Ownership: only the supervisor of this student
        if (!_supervisorPlacementIds.Contains(report.PlacementId))
        {
            return Forbid();
        }

        return View(BuildReviewModel(report));
    }

    // POST /WeeklyReports/Review  -> comment submitted
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Supervisor)]
    public IActionResult Review(WeeklyReportReviewViewModel model)
    {
        WeeklyReportViewModel? existing = _reports.FirstOrDefault(r => r.ReportId == model.ReportId);
        if (existing == null)
        {
            return NotFound();
        }

        if (!_supervisorPlacementIds.Contains(existing.PlacementId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            // The read-only parts were not posted, so load them again
            WeeklyReportReviewViewModel again = BuildReviewModel(existing);
            again.SupervisorComment = model.SupervisorComment;
            return View(again);
        }

        existing.SupervisorComment = model.SupervisorComment;
        return RedirectToAction("Reviews");
    }

    // =====================================================
    // COORDINATOR (read-only)
    // =====================================================

    // GET /WeeklyReports/All  -> every report
    [Authorize(Roles = Roles.Coordinator)]
    public IActionResult All()
    {
        return View(BuildRows(_reports));
    }

    // GET /WeeklyReports/Details/2  -> one report, read-only
    [Authorize(Roles = Roles.Coordinator)]
    public IActionResult Details(int id)
    {
        WeeklyReportViewModel? report = _reports.FirstOrDefault(r => r.ReportId == id);
        if (report == null)
        {
            return NotFound();
        }

        ViewBag.StudentName = _studentNames[report.PlacementId];
        return View(report);
    }

    // =====================================================
    // Helpers
    // =====================================================

    private List<WeeklyReportListItemViewModel> BuildRows(List<WeeklyReportViewModel> reports)
    {
        List<WeeklyReportListItemViewModel> rows = new List<WeeklyReportListItemViewModel>();

        foreach (WeeklyReportViewModel r in reports.OrderByDescending(x => x.WeekStartDate))
        {
            WeeklyReportListItemViewModel row = new WeeklyReportListItemViewModel();
            row.ReportId = r.ReportId;
            row.PlacementId = r.PlacementId;
            row.StudentName = _studentNames[r.PlacementId];
            row.CompanyName = _companyNames[r.PlacementId];
            row.WeekStartDate = r.WeekStartDate;
            row.SubmittedAt = r.SubmittedAt ?? DateTime.Now;
            row.IsReviewed = r.IsLocked();   // reviewed = a supervisor comment is saved
            rows.Add(row);
        }

        return rows;
    }

    private WeeklyReportReviewViewModel BuildReviewModel(WeeklyReportViewModel report)
    {
        WeeklyReportReviewViewModel model = new WeeklyReportReviewViewModel();
        model.ReportId = report.ReportId;
        model.StudentName = _studentNames[report.PlacementId];
        model.WeekStartDate = report.WeekStartDate;
        model.Summary = report.Summary;
        model.LearningsAndChallenges = report.LearningsAndChallenges;
        model.SupervisorComment = report.SupervisorComment ?? "";
        return model;
    }
}
