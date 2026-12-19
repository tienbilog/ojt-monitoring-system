using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Extensions;
using OjtMonitoringSystem.Models;
using OjtMonitoringSystem.Services.Contracts;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

// MS-008. Every action has its own role:
//   Student     -> Index, Create, Edit   (their own reports only)
//   Supervisor  -> Reviews, Review       (assigned students only)
//   Coordinator -> All, Details          (read-only)
public class WeeklyReportsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IPlacementService _placementService;

    public WeeklyReportsController(ApplicationDbContext db, IPlacementService placementService)
    {
        _db = db;
        _placementService = placementService;
    }

    // =====================================================
    // STUDENT
    // =====================================================

    // GET /WeeklyReports  -> my reports
    [Authorize(Roles = Roles.Student)]
    public async Task<IActionResult> Index()
    {
        string userId = User.GetUserId() ?? "";

        // Filter in the query, so a student never even loads other students' reports
        List<WeeklyReport> reports = await _db.WeeklyReports
            .Where(r => r.Placement.StudentId == userId)
            .OrderByDescending(r => r.WeekStartDate)
            .ToListAsync();

        List<WeeklyReportViewModel> model = new List<WeeklyReportViewModel>();
        foreach (WeeklyReport report in reports)
        {
            model.Add(ToViewModel(report));
        }

        return View(model);
    }

    // GET /WeeklyReports/Create  -> empty form
    [Authorize(Roles = Roles.Student)]
    public async Task<IActionResult> Create()
    {
        string userId = User.GetUserId() ?? "";

        Placement? placement = await _placementService.GetActivePlacementForStudentAsync(userId);
        if (placement == null)
        {
            TempData["Message"] = "You need an active placement before you can submit a report.";
            return RedirectToAction("Index");
        }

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
    public async Task<IActionResult> Create(WeeklyReportViewModel model)
    {
        string userId = User.GetUserId() ?? "";

        // The placement comes from the logged-in student, never from the form
        Placement? placement = await _placementService.GetActivePlacementForStudentAsync(userId);
        if (placement == null)
        {
            TempData["Message"] = "You need an active placement before you can submit a report.";
            return RedirectToAction("Index");
        }

        if (!model.IsMonday())
        {
            ModelState.AddModelError("WeekStartDate", "Week start must be a Monday.");
        }

        // One report per placement per week
        DateTime weekStart = model.WeekStartDate.Date;
        bool alreadyExists = await _db.WeeklyReports
            .AnyAsync(r => r.PlacementId == placement.PlacementId && r.WeekStartDate == weekStart);

        if (alreadyExists)
        {
            ModelState.AddModelError("WeekStartDate", "A report for this week was already submitted.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        WeeklyReport report = new WeeklyReport();
        report.PlacementId = placement.PlacementId;
        report.WeekStartDate = weekStart;
        report.Summary = model.Summary;
        report.LearningsAndChallenges = model.LearningsAndChallenges;
        report.SubmittedAt = DateTime.UtcNow;

        _db.WeeklyReports.Add(report);
        await _db.SaveChangesAsync();

        return RedirectToAction("Index");
    }

    // GET /WeeklyReports/Edit/2  -> form filled in
    [Authorize(Roles = Roles.Student)]
    public async Task<IActionResult> Edit(int id)
    {
        string userId = User.GetUserId() ?? "";

        WeeklyReport? report = await _db.WeeklyReports
            .Include(r => r.Placement)
            .FirstOrDefaultAsync(r => r.ReportId == id);

        if (report == null)
        {
            return NotFound();
        }

        // Ownership: students can only open their own reports
        if (report.Placement.StudentId != userId)
        {
            return Forbid();
        }

        // Once the supervisor has commented, the student cannot edit
        if (!string.IsNullOrWhiteSpace(report.SupervisorComment))
        {
            return Forbid();
        }

        return View(ToViewModel(report));
    }

    // POST /WeeklyReports/Edit  -> form submitted
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Student)]
    public async Task<IActionResult> Edit(WeeklyReportViewModel model)
    {
        string userId = User.GetUserId() ?? "";

        WeeklyReport? report = await _db.WeeklyReports
            .Include(r => r.Placement)
            .FirstOrDefaultAsync(r => r.ReportId == model.ReportId);

        if (report == null)
        {
            return NotFound();
        }

        if (report.Placement.StudentId != userId)
        {
            return Forbid();
        }

        if (!string.IsNullOrWhiteSpace(report.SupervisorComment))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.WeekStartDate = report.WeekStartDate;   // not editable, so reload it
            return View(model);
        }

        // Only these two fields can be changed by the student
        report.Summary = model.Summary;
        report.LearningsAndChallenges = model.LearningsAndChallenges;

        await _db.SaveChangesAsync();

        return RedirectToAction("Index");
    }

    // =====================================================
    // SUPERVISOR
    // =====================================================

    // GET /WeeklyReports/Reviews  -> reports of my students
    [Authorize(Roles = Roles.Supervisor)]
    public async Task<IActionResult> Reviews()
    {
        string userId = User.GetUserId() ?? "";

        IQueryable<WeeklyReport> query = _db.WeeklyReports
            .Where(r => r.Placement.SupervisorId == userId);

        return View(await BuildRowsAsync(query));
    }

    // GET /WeeklyReports/Review/3  -> comment form
    [Authorize(Roles = Roles.Supervisor)]
    public async Task<IActionResult> Review(int id)
    {
        string userId = User.GetUserId() ?? "";

        WeeklyReport? report = await _db.WeeklyReports
            .Include(r => r.Placement)
            .ThenInclude(p => p.Student)
            .FirstOrDefaultAsync(r => r.ReportId == id);

        if (report == null)
        {
            return NotFound();
        }

        // Ownership: only the supervisor of this student
        bool owns = await _placementService.SupervisorOwnsPlacementAsync(userId, report.PlacementId);
        if (!owns)
        {
            return Forbid();
        }

        return View(ToReviewModel(report));
    }

    // POST /WeeklyReports/Review  -> comment submitted
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Supervisor)]
    public async Task<IActionResult> Review(WeeklyReportReviewViewModel model)
    {
        string userId = User.GetUserId() ?? "";

        WeeklyReport? report = await _db.WeeklyReports
            .Include(r => r.Placement)
            .ThenInclude(p => p.Student)
            .FirstOrDefaultAsync(r => r.ReportId == model.ReportId);

        if (report == null)
        {
            return NotFound();
        }

        bool owns = await _placementService.SupervisorOwnsPlacementAsync(userId, report.PlacementId);
        if (!owns)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            // The read-only parts were not posted, so load them again
            WeeklyReportReviewViewModel again = ToReviewModel(report);
            again.SupervisorComment = model.SupervisorComment;
            return View(again);
        }

        report.SupervisorComment = model.SupervisorComment;
        await _db.SaveChangesAsync();

        return RedirectToAction("Reviews");
    }

    // =====================================================
    // COORDINATOR (read-only)
    // =====================================================

    // GET /WeeklyReports/All  -> every report
    [Authorize(Roles = Roles.Coordinator)]
    public async Task<IActionResult> All()
    {
        return View(await BuildRowsAsync(_db.WeeklyReports));
    }

    // GET /WeeklyReports/Details/2  -> one report, read-only
    [Authorize(Roles = Roles.Coordinator)]
    public async Task<IActionResult> Details(int id)
    {
        WeeklyReport? report = await _db.WeeklyReports
            .Include(r => r.Placement)
            .ThenInclude(p => p.Student)
            .FirstOrDefaultAsync(r => r.ReportId == id);

        if (report == null)
        {
            return NotFound();
        }

        ViewBag.StudentName = report.Placement.Student.FullName;
        return View(ToViewModel(report));
    }

    // =====================================================
    // Helpers
    // =====================================================

    private static WeeklyReportViewModel ToViewModel(WeeklyReport report)
    {
        WeeklyReportViewModel model = new WeeklyReportViewModel();
        model.ReportId = report.ReportId;
        model.PlacementId = report.PlacementId;
        model.WeekStartDate = report.WeekStartDate;
        model.Summary = report.Summary;
        model.LearningsAndChallenges = report.LearningsAndChallenges;
        model.SupervisorComment = report.SupervisorComment;
        model.SubmittedAt = report.SubmittedAt;
        return model;
    }

    private static WeeklyReportReviewViewModel ToReviewModel(WeeklyReport report)
    {
        WeeklyReportReviewViewModel model = new WeeklyReportReviewViewModel();
        model.ReportId = report.ReportId;
        model.StudentName = report.Placement.Student.FullName;
        model.WeekStartDate = report.WeekStartDate;
        model.Summary = report.Summary;
        model.LearningsAndChallenges = report.LearningsAndChallenges;
        model.SupervisorComment = report.SupervisorComment ?? "";
        return model;
    }

    // Turns a report query into list rows (used by the supervisor and coordinator lists)
    private async Task<List<WeeklyReportListItemViewModel>> BuildRowsAsync(IQueryable<WeeklyReport> query)
    {
        List<WeeklyReportListItemViewModel> rows = await query
            .OrderByDescending(r => r.WeekStartDate)
            .Select(r => new WeeklyReportListItemViewModel
            {
                ReportId = r.ReportId,
                PlacementId = r.PlacementId,
                StudentName = r.Placement.Student.FullName,
                CompanyName = r.Placement.Company.Name,
                WeekStartDate = r.WeekStartDate,
                SubmittedAt = r.SubmittedAt,
                // reviewed = a supervisor comment is saved
                IsReviewed = r.SupervisorComment != null && r.SupervisorComment != ""
            })
            .ToListAsync();

        return rows;
    }
}
