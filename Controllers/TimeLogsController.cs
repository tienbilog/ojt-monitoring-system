using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Extensions;
using OjtMonitoringSystem.Models;
using OjtMonitoringSystem.Services;
using OjtMonitoringSystem.Services.Contracts;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

// MS-005 / MS-006 (US-005, US-006). Owner: Member C.
//   Student:     Index, Create, Edit      (own logs only)
//   Supervisor:  Review, Approve, Reject  (own interns only)
//   Coordinator: Student/{placementId}    (read-only)
// Authorization rules: docs/authorization-checklist.md. Every action that takes an id checks ownership.
public class TimeLogsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IProgressService _progress;      // Member D's service

    public TimeLogsController(ApplicationDbContext db, IProgressService progress)
    {
        _db = db;
        _progress = progress;
    }

    // =====================================================================
    // STUDENT
    // =====================================================================

    [Authorize(Roles = Roles.Student)]
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var placement = await GetActivePlacementAsync(User.GetUserId());
        if (placement is null)
            return View(new StudentTimeLogsViewModel { HasActivePlacement = false });

        var logs = await _db.Set<TimeLog>()
            .Where(l => l.PlacementId == placement.PlacementId)
            .ToListAsync();

        return View(new StudentTimeLogsViewModel
        {
            HasActivePlacement = true,
            PlacementLabel = await GetCompanyNameAsync(placement.CompanyId),
            PlacementStart = placement.StartDate,
            PlacementEnd = placement.EndDate,
            Items = logs.OrderByDescending(l => l.LogDate)
                        .ThenByDescending(l => l.TimeIn)
                        .Select(ToItem)
                        .ToList()
        });
    }

    [Authorize(Roles = Roles.Student)]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var placement = await GetActivePlacementAsync(User.GetUserId());
        if (placement is null) return RedirectToAction(nameof(Index));

        // Start on today, kept inside the placement period.
        var date = DateTime.Today;
        if (date < placement.StartDate.Date) date = placement.StartDate.Date;
        if (date > placement.EndDate.Date) date = placement.EndDate.Date;

        var model = new TimeLogFormViewModel { LogDate = date };
        await FillFormContextAsync(model, placement, null);
        return View(model);
    }

    [Authorize(Roles = Roles.Student)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TimeLogFormViewModel model)
    {
        // The placement comes from the signed-in student, never from the form.
        var placement = await GetActivePlacementAsync(User.GetUserId());
        if (placement is null) return RedirectToAction(nameof(Index));

        model.LogId = null;
        model.TasksDone = model.TasksDone?.Trim() ?? string.Empty;

        if (ModelState.IsValid) await ValidateLogAsync(model, placement, null);
        if (!ModelState.IsValid)
        {
            await FillFormContextAsync(model, placement, null);
            return View(model);
        }

        var log = new TimeLog
        {
            PlacementId = placement.PlacementId,
            LogDate = model.LogDate!.Value.Date,
            TimeIn = model.TimeIn!.Value,
            TimeOut = model.TimeOut!.Value,
            BreakMinutes = model.BreakMinutes!.Value,
            Hours = TimeLogCalculator.ComputeHours(model.TimeIn.Value, model.TimeOut.Value, model.BreakMinutes.Value),
            TasksDone = model.TasksDone,
            Status = LogStatus.Pending
        };
        _db.Set<TimeLog>().Add(log);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // The unique index on (PlacementId, LogDate) caught a double submit.
            ModelState.AddModelError(nameof(model.LogDate), ErrorMessages.DuplicateLogDate);
            await FillFormContextAsync(model, placement, null);
            return View(model);
        }

        TempData["Success"] = "Time log submitted. It is now pending your supervisor's review.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Student)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var (log, placement) = await LoadLogWithPlacementAsync(id);
        if (log is null || placement is null) return NotFound();
        if (placement.StudentId != User.GetUserId()) return Forbid();      // TS-11

        if (log.Status == LogStatus.Approved)                              // E-010
        {
            TempData["Error"] = ErrorMessages.ApprovedLogLocked;
            return RedirectToAction(nameof(Index));
        }

        var model = new TimeLogFormViewModel
        {
            LogId = log.LogId,
            LogDate = log.LogDate,
            TimeIn = log.TimeIn,
            TimeOut = log.TimeOut,
            BreakMinutes = log.BreakMinutes,
            TasksDone = log.TasksDone
        };
        await FillFormContextAsync(model, placement, log);
        return View(model);
    }

    [Authorize(Roles = Roles.Student)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TimeLogFormViewModel model)
    {
        var (log, placement) = await LoadLogWithPlacementAsync(id);
        if (log is null || placement is null) return NotFound();
        if (placement.StudentId != User.GetUserId()) return Forbid();      // TS-11

        if (log.Status == LogStatus.Approved)                              // E-010, TS-10
        {
            TempData["Error"] = ErrorMessages.ApprovedLogLocked;
            return RedirectToAction(nameof(Index));
        }

        model.LogId = id;                                                  // the route id wins
        model.TasksDone = model.TasksDone?.Trim() ?? string.Empty;

        if (ModelState.IsValid) await ValidateLogAsync(model, placement, id);
        if (!ModelState.IsValid)
        {
            await FillFormContextAsync(model, placement, log);
            return View(model);
        }

        log.LogDate = model.LogDate!.Value.Date;
        log.TimeIn = model.TimeIn!.Value;
        log.TimeOut = model.TimeOut!.Value;
        log.BreakMinutes = model.BreakMinutes!.Value;
        log.Hours = TimeLogCalculator.ComputeHours(log.TimeIn, log.TimeOut, log.BreakMinutes);
        log.TasksDone = model.TasksDone;

        // A fixed rejected log goes back to the supervisor.
        if (log.Status == LogStatus.Rejected)
        {
            log.Status = LogStatus.Pending;
            log.SupervisorRemarks = null;
            log.ReviewedAt = null;
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(model.LogDate), ErrorMessages.DuplicateLogDate);
            await FillFormContextAsync(model, placement, log);
            return View(model);
        }

        TempData["Success"] = "Time log updated.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    // SUPERVISOR
    // =====================================================================

    [Authorize(Roles = Roles.Supervisor)]
    [HttpGet]
    public async Task<IActionResult> Review(string? status)
    {
        var userId = User.GetUserId();

        var filter = status is LogStatus.Approved or LogStatus.Rejected or "All"
            ? status
            : LogStatus.Pending;

        // Only the logs of placements assigned to THIS supervisor (US-006).
        var query =
            from l in _db.Set<TimeLog>()
            join p in _db.Set<Placement>() on l.PlacementId equals p.PlacementId
            join u in _db.Set<ApplicationUser>() on p.StudentId equals u.Id
            join c in _db.Set<Company>() on p.CompanyId equals c.CompanyId
            where p.SupervisorId == userId
            select new { Log = l, StudentName = u.FullName, u.StudentNumber, CompanyName = c.Name };

        if (filter != "All")
            query = query.Where(x => x.Log.Status == filter);

        var rows = await query.ToListAsync();

        // Oldest first when there is work to do, newest first when browsing history.
        var ordered = filter == LogStatus.Pending
            ? rows.OrderBy(r => r.Log.LogDate).ThenBy(r => r.Log.TimeIn)
            : rows.OrderByDescending(r => r.Log.LogDate).ThenByDescending(r => r.Log.TimeIn);

        var pendingCount = await (
            from l in _db.Set<TimeLog>()
            join p in _db.Set<Placement>() on l.PlacementId equals p.PlacementId
            where p.SupervisorId == userId && l.Status == LogStatus.Pending
            select l.LogId).CountAsync();

        return View(new ReviewViewModel
        {
            Status = filter,
            PendingCount = pendingCount,
            Items = ordered.Select(r => new ReviewLogItem
            {
                LogId = r.Log.LogId,
                LogDate = r.Log.LogDate,
                TimeIn = r.Log.TimeIn,
                TimeOut = r.Log.TimeOut,
                BreakMinutes = r.Log.BreakMinutes,
                Hours = r.Log.Hours,
                TasksDone = r.Log.TasksDone,
                Status = r.Log.Status,
                SupervisorRemarks = r.Log.SupervisorRemarks,
                ReviewedAt = r.Log.ReviewedAt,
                StudentName = r.StudentName,
                StudentNumber = r.StudentNumber,
                CompanyName = r.CompanyName
            }).ToList()
        });
    }

    [Authorize(Roles = Roles.Supervisor)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var (log, placement) = await LoadLogWithPlacementAsync(id);
        if (log is null || placement is null) return NotFound();
        if (placement.SupervisorId != User.GetUserId()) return Forbid();   // TS-11

        if (log.Status != LogStatus.Pending)
        {
            TempData["Error"] = "This log has already been reviewed.";
            return RedirectToAction(nameof(Review));
        }

        log.Status = LogStatus.Approved;
        log.SupervisorRemarks = null;
        log.ReviewedAt = DateTime.Now;
        await _db.SaveChangesAsync();

        // MS-007: the approval may bring the student to the required hours. D's service then marks the
        // placement Completed (TS-16), which is what unlocks the supervisor's evaluation (US-009).
        await _progress.RefreshCompletionAsync(placement.PlacementId);
        await _db.Entry(placement).ReloadAsync();

        TempData["Success"] = placement.Status == PlacementStatus.Completed
            ? "Log approved. This student has now completed the required hours."
            : "Log approved.";
        return RedirectToAction(nameof(Review));
    }

    [Authorize(Roles = Roles.Supervisor)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(RejectLogInput input)
    {
        var (log, placement) = await LoadLogWithPlacementAsync(input.LogId);
        if (log is null || placement is null) return NotFound();
        if (placement.SupervisorId != User.GetUserId()) return Forbid();   // TS-11

        if (!ModelState.IsValid)                                            // E-009, TS-08
        {
            TempData["Error"] = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrEmpty(m)) ?? ErrorMessages.RemarksRequiredOnReject;
            return RedirectToAction(nameof(Review));
        }

        if (log.Status != LogStatus.Pending)
        {
            TempData["Error"] = "This log has already been reviewed.";
            return RedirectToAction(nameof(Review));
        }

        log.Status = LogStatus.Rejected;
        log.SupervisorRemarks = input.Remarks!.Trim();
        log.ReviewedAt = DateTime.Now;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Log rejected. The student can fix it and resubmit.";
        return RedirectToAction(nameof(Review));
    }

    // =====================================================================
    // COORDINATOR (read-only)
    // =====================================================================

    // Route: /TimeLogs/Student/{id}  where id = the PlacementId (the dashboard links here).
    [Authorize(Roles = Roles.Coordinator)]
    [HttpGet]
    public async Task<IActionResult> Student(int id)
    {
        var placement = await _db.Set<Placement>().FirstOrDefaultAsync(p => p.PlacementId == id);
        if (placement is null) return NotFound();

        var student = await _db.Set<ApplicationUser>().FirstOrDefaultAsync(u => u.Id == placement.StudentId);
        var supervisor = await _db.Set<ApplicationUser>().FirstOrDefaultAsync(u => u.Id == placement.SupervisorId);

        var logs = await _db.Set<TimeLog>().Where(l => l.PlacementId == placement.PlacementId).ToListAsync();

        return View(new CoordinatorStudentLogsViewModel
        {
            PlacementId = placement.PlacementId,
            StudentName = student?.FullName ?? "(unknown student)",
            StudentNumber = student?.StudentNumber,
            CompanyName = await GetCompanyNameAsync(placement.CompanyId) ?? "(unknown company)",
            SupervisorName = supervisor?.FullName ?? "(unknown supervisor)",
            PlacementStart = placement.StartDate,
            PlacementEnd = placement.EndDate,
            RequiredHours = placement.RequiredHours,
            PlacementStatus = placement.Status,
            Items = logs.OrderByDescending(l => l.LogDate)
                        .ThenByDescending(l => l.TimeIn)
                        .Select(ToItem)
                        .ToList()
        });
    }

    // =====================================================================
    // Helpers
    // =====================================================================

    private Task<Placement?> GetActivePlacementAsync(string? studentId) =>
        _db.Set<Placement>().FirstOrDefaultAsync(p =>
            p.StudentId == studentId && p.Status == PlacementStatus.Active);

    private async Task<(TimeLog? Log, Placement? Placement)> LoadLogWithPlacementAsync(int logId)
    {
        var log = await _db.Set<TimeLog>().FirstOrDefaultAsync(l => l.LogId == logId);
        if (log is null) return (null, null);

        var placement = await _db.Set<Placement>().FirstOrDefaultAsync(p => p.PlacementId == log.PlacementId);
        return (log, placement);
    }

    private Task<string?> GetCompanyNameAsync(int companyId) =>
        _db.Set<Company>().Where(c => c.CompanyId == companyId).Select(c => (string?)c.Name).FirstOrDefaultAsync();

    // Rules that need no database live in TimeLogCalculator.Validate (E-005, E-006, E-011, E-012).
    // The duplicate-date rule (E-007) needs the database, so it is checked here.
    private async Task ValidateLogAsync(TimeLogFormViewModel model, Placement placement, int? excludeLogId)
    {
        var date = model.LogDate!.Value.Date;

        var errors = TimeLogCalculator.Validate(
            date, model.TimeIn!.Value, model.TimeOut!.Value, model.BreakMinutes!.Value,
            DateTime.Today, placement.StartDate, placement.EndDate);

        foreach (var error in errors)
            ModelState.AddModelError(error.Field, error.Message);

        var exclude = excludeLogId ?? 0;
        var duplicate = await _db.Set<TimeLog>().AnyAsync(l =>
            l.PlacementId == placement.PlacementId && l.LogDate == date && l.LogId != exclude);

        if (duplicate)
            ModelState.AddModelError(nameof(model.LogDate), ErrorMessages.DuplicateLogDate);
    }

    private async Task FillFormContextAsync(TimeLogFormViewModel model, Placement placement, TimeLog? log)
    {
        model.PlacementLabel = await GetCompanyNameAsync(placement.CompanyId);
        model.PlacementStart = placement.StartDate;
        model.PlacementEnd = placement.EndDate;
        model.Status = log?.Status;
        model.SupervisorRemarks = log?.SupervisorRemarks;
    }

    private static TimeLogListItem ToItem(TimeLog l) => new()
    {
        LogId = l.LogId,
        LogDate = l.LogDate,
        TimeIn = l.TimeIn,
        TimeOut = l.TimeOut,
        BreakMinutes = l.BreakMinutes,
        Hours = l.Hours,
        TasksDone = l.TasksDone,
        Status = l.Status,
        SupervisorRemarks = l.SupervisorRemarks,
        ReviewedAt = l.ReviewedAt
    };
}