using System.Linq.Expressions;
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

// MS-005 / MS-006 (US-005, US-006), FSD v1.1: clock in/out, weekly supervisor review.
//   Student:     Index, ClockIn, ClockOut, EditTasks   (own logs only)
//   Supervisor:  Review, Approve, ApproveWeek, Reject, Adjust   (own interns only)
//   Coordinator: Student/{placementId}                 (read-only)
// The rules live in TimeLogCalculator; this controller does the lookups, the ownership checks and the saving.
public class TimeLogsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IProgressService _progress;

    private readonly IPlacementService _placements;

    public TimeLogsController(ApplicationDbContext db, IProgressService progress, IPlacementService placements)
    {
        _placements = placements;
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
        // Completed students can still view their logs.
        var placement = await _placements.GetStudentViewPlacementAsync(User.GetUserId() ?? "");
        if (placement is null)
            return View(new StudentTimeLogsViewModel { HasPlacement = false });

        // FSD 8.1: the free host has no scheduler, so the 12h flag and the 24h auto-close run on page load.
        await ApplyPageLoadChecksAsync(l => l.PlacementId == placement.PlacementId);

        var logs = await _db.TimeLogs.Where(l => l.PlacementId == placement.PlacementId).ToListAsync();
        var open = logs.FirstOrDefault(l => l.Status == LogStatus.Open);
        var today = PhilippineTime.LocalDate(DateTime.UtcNow);

        return View(new StudentTimeLogsViewModel
        {
            HasPlacement = true,
            IsCompleted = placement.Status == PlacementStatus.Completed,
            PlacementLabel = await GetCompanyNameAsync(placement.CompanyId),
            PlacementStart = placement.StartDate,
            PlacementEnd = placement.EndDate,
            HasLogToday = logs.Any(l => l.LogDate.Date == today),
            OpenLog = open is null ? null : ToItem(open),
            Items = logs.Where(l => l.Status != LogStatus.Open)
                        .OrderByDescending(l => l.LogDate)
                        .ThenByDescending(l => l.TimeIn)
                        .Select(ToItem)
                        .ToList()
        });
    }

    [Authorize(Roles = Roles.Student)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ClockIn()
    {
        var placement = await GetActivePlacementAsync(User.GetUserId());
        if (placement is null)
        {
            TempData["Error"] = ErrorMessages.ClockInOutsidePlacement;          // E-009
            return RedirectToAction(nameof(Index));
        }

        await ApplyPageLoadChecksAsync(l => l.PlacementId == placement.PlacementId);

        var now = DateTime.UtcNow;                                               // server clock only
        var localDate = PhilippineTime.LocalDate(now);

        var hasOpenLog = await _db.TimeLogs.AnyAsync(l =>
            l.PlacementId == placement.PlacementId && l.Status == LogStatus.Open);
        var hasLogForDate = await _db.TimeLogs.AnyAsync(l =>
            l.PlacementId == placement.PlacementId && l.LogDate == localDate);

        var error = TimeLogCalculator.ValidateClockIn(
            localDate, true, placement.StartDate, placement.EndDate, hasOpenLog, hasLogForDate);   // TS-06, 07, 18
        if (error is not null)
        {
            TempData["Error"] = error;
            return RedirectToAction(nameof(Index));
        }

        _db.TimeLogs.Add(TimeLogCalculator.NewOpenLog(placement.PlacementId, now));
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // The unique index on (PlacementId, LogDate) caught a double click.
            TempData["Error"] = ErrorMessages.DuplicateLogDate;
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "You are clocked in.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Student)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ClockOut(string? tasksDone)
    {
        // Look up the open log itself: the placement may have been Completed while the student was clocked in.
        var userId = User.GetUserId();
        var log = await _db.TimeLogs.FirstOrDefaultAsync(l =>
            l.Placement.StudentId == userId
            && l.Placement.Status != PlacementStatus.Cancelled
            && l.Status == LogStatus.Open);

        if (log is null)
        {
            TempData["Error"] = ErrorMessages.NotClockedIn;                      // E-015
            return RedirectToAction(nameof(Index));
        }

        var now = DateTime.UtcNow;

        // Open for more than 24 hours: the system closes it (TS-21) and the student fills in the tasks afterwards.
        if (TimeLogCalculator.IsAutoCloseDue(log.TimeIn, now))
        {
            TimeLogCalculator.ApplyPageLoadChecks(log, now);
            await _db.SaveChangesAsync();
            TempData["Error"] = "Your clock-in was open for more than 24 hours, so the system closed it. Please add your tasks done.";
            return RedirectToAction(nameof(EditTasks), new { id = log.LogId });
        }

        tasksDone = tasksDone?.Trim() ?? string.Empty;
        if (tasksDone.Length == 0)
        {
            TempData["Error"] = "Tasks done is required.";
            return RedirectToAction(nameof(Index));
        }
        if (tasksDone.Length > 500)
        {
            TempData["Error"] = "Tasks done cannot be longer than 500 characters.";
            return RedirectToAction(nameof(Index));
        }

        TimeLogCalculator.ClockOut(log, now, tasksDone);                         // TS-05, TS-20
        await _db.SaveChangesAsync();

        TempData["Success"] = "You are clocked out. Your log is pending your supervisor's review.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Student)]
    [HttpGet]
    public async Task<IActionResult> EditTasks(int id)
    {
        var (log, placement) = await LoadLogWithPlacementAsync(id);
        if (log is null || placement is null) return NotFound();
        if (placement.StudentId != User.GetUserId()) return Forbid();            // TS-11

        var blocked = CheckTasksEditable(log);
        if (blocked is not null) return blocked;

        return View(ToTaskModel(log));
    }

    // Only the tasks done can change. There are no time fields, so any time value in the request is ignored (TS-19).
    [Authorize(Roles = Roles.Student)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTasks(int id, TaskEditViewModel model)
    {
        var (log, placement) = await LoadLogWithPlacementAsync(id);
        if (log is null || placement is null) return NotFound();
        if (placement.StudentId != User.GetUserId()) return Forbid();            // TS-11

        var blocked = CheckTasksEditable(log);                                    // E-008, TS-10
        if (blocked is not null) return blocked;

        model.TasksDone = model.TasksDone?.Trim() ?? string.Empty;
        if (model.TasksDone.Length == 0)
            ModelState.AddModelError(nameof(model.TasksDone), "Tasks done is required.");

        if (!ModelState.IsValid)
        {
            var form = ToTaskModel(log);
            form.TasksDone = model.TasksDone;
            return View(form);
        }

        log.TasksDone = model.TasksDone;

        // A fixed rejected log goes back to the supervisor.
        if (log.Status == LogStatus.Rejected)
        {
            log.Status = LogStatus.Pending;
            log.SupervisorRemarks = null;
            log.ReviewedAt = null;
        }

        await _db.SaveChangesAsync();

        TempData["Success"] = "Tasks updated.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    // SUPERVISOR (weekly review)
    // =====================================================================

    // Route: /TimeLogs/Review?week=2026-12-21   (any date; the page shows the Monday-to-Sunday week that contains it)
    [Authorize(Roles = Roles.Supervisor)]
    [HttpGet]
    public async Task<IActionResult> Review(DateTime? week)
    {
        var userId = User.GetUserId();
        await ApplyPageLoadChecksAsync(l => l.Placement.SupervisorId == userId);

        var weekStart = TimeLogCalculator.WeekStart(week ?? PhilippineTime.LocalDate(DateTime.UtcNow));
        var weekEnd = weekStart.AddDays(6);

        var rows = await (
            from l in _db.TimeLogs
            join p in _db.Placements on l.PlacementId equals p.PlacementId
            join s in _db.Users on p.StudentId equals s.Id
            join c in _db.Companies on p.CompanyId equals c.CompanyId
            where p.SupervisorId == userId
                  && l.Status != LogStatus.Open
                  && l.LogDate >= weekStart && l.LogDate <= weekEnd
            select new { Log = l, StudentName = s.FullName, StudentNumber = s.StudentNumber, CompanyName = c.Name }
        ).ToListAsync();

        var pendingCount = await _db.TimeLogs.CountAsync(l =>
            l.Placement.SupervisorId == userId && l.Status == LogStatus.Pending);

        var logsInWeek = rows.Select(r => r.Log).ToList();
        var approvable = TimeLogCalculator.GetApprovableInWeek(logsInWeek, weekStart);

        return View(new ReviewViewModel
        {
            WeekStart = weekStart,
            PendingCount = pendingCount,
            ApprovableCount = approvable.Count,
            FlaggedPendingCount = logsInWeek.Count(l => l.Status == LogStatus.Pending && l.IsFlagged),
            Items = rows
                .OrderBy(r => r.StudentName).ThenBy(r => r.Log.LogDate)
                .Select(r => ToReviewItem(r.Log, r.StudentName, r.StudentNumber, r.CompanyName))
                .ToList()
        });
    }

    [Authorize(Roles = Roles.Supervisor)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, DateTime? week)
    {
        var (log, placement) = await LoadLogWithPlacementAsync(id);
        if (log is null || placement is null) return NotFound();
        if (placement.SupervisorId != User.GetUserId()) return Forbid();         // TS-11

        if (log.Status != LogStatus.Pending)
        {
            TempData["Error"] = log.Status == LogStatus.Approved
                ? ErrorMessages.ApprovedLogLocked                                 // E-008
                : "This log has already been reviewed.";
            return ReviewRedirect(week);
        }

        log.Status = LogStatus.Approved;
        if (!log.IsAdjusted) log.SupervisorRemarks = null;                        // an adjustment remark is kept
        log.ReviewedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await RefreshCompletionAsync(placement);

        TempData["Success"] = placement.Status == PlacementStatus.Completed
            ? "Log approved. This student has now completed the required hours."
            : "Log approved.";
        return ReviewRedirect(week);
    }

    // "Approve week" (TS-24): approves the unflagged pending logs. Flagged logs stay Pending.
    [Authorize(Roles = Roles.Supervisor)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveWeek(DateTime week)
    {
        var userId = User.GetUserId();
        var weekStart = TimeLogCalculator.WeekStart(week);
        var weekEnd = weekStart.AddDays(6);

        var pending = await _db.TimeLogs
            .Where(l => l.Placement.SupervisorId == userId
                        && l.Status == LogStatus.Pending
                        && l.LogDate >= weekStart && l.LogDate <= weekEnd)
            .ToListAsync();

        var approvable = TimeLogCalculator.GetApprovableInWeek(pending, weekStart);
        var now = DateTime.UtcNow;
        foreach (var log in approvable)
        {
            log.Status = LogStatus.Approved;
            log.ReviewedAt = now;
        }
        await _db.SaveChangesAsync();

        foreach (var placementId in approvable.Select(l => l.PlacementId).Distinct())
            await _progress.RefreshCompletionAsync(placementId);

        var skipped = pending.Count - approvable.Count;
        if (approvable.Count == 0)
            TempData["Error"] = "There are no unflagged pending logs to approve in this week.";
        else
            TempData["Success"] = $"Approved {approvable.Count} log(s)."
                + (skipped > 0 ? $" {skipped} flagged log(s) need an individual decision." : string.Empty);

        return ReviewRedirect(weekStart);
    }

    [Authorize(Roles = Roles.Supervisor)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(RejectLogInput input)
    {
        var (log, placement) = await LoadLogWithPlacementAsync(input.LogId);
        if (log is null || placement is null) return NotFound();
        if (placement.SupervisorId != User.GetUserId()) return Forbid();         // TS-11

        if (!ModelState.IsValid)                                                  // E-007, TS-08
        {
            TempData["Error"] = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrEmpty(m)) ?? ErrorMessages.RemarksRequiredOnReject;
            return ReviewRedirect(input.Week);
        }

        if (log.Status != LogStatus.Pending)
        {
            TempData["Error"] = log.Status == LogStatus.Approved
                ? ErrorMessages.ApprovedLogLocked
                : "This log has already been reviewed.";
            return ReviewRedirect(input.Week);
        }

        log.Status = LogStatus.Rejected;
        log.SupervisorRemarks = input.Remarks!.Trim();
        log.ReviewedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Log rejected. The student can fix the tasks done and resubmit.";
        return ReviewRedirect(input.Week);
    }

    // Adjust the time in and/or time out of a PENDING log with a remark (TS-22, TS-23, TS-25).
    [Authorize(Roles = Roles.Supervisor)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Adjust(AdjustLogInput input)
    {
        var (log, placement) = await LoadLogWithPlacementAsync(input.LogId);
        if (log is null || placement is null) return NotFound();
        if (placement.SupervisorId != User.GetUserId()) return Forbid();         // TS-11

        if (log.Status == LogStatus.Approved)                                     // E-008, TS-25
        {
            TempData["Error"] = ErrorMessages.ApprovedLogLocked;
            return ReviewRedirect(input.Week);
        }
        if (log.Status != LogStatus.Pending)
        {
            TempData["Error"] = "Only pending logs can be adjusted.";
            return ReviewRedirect(input.Week);
        }
        if (!ModelState.IsValid || input.NewTimeIn is null || input.NewTimeOut is null)
        {
            TempData["Error"] = "Enter both the new time in and the new time out.";
            return ReviewRedirect(input.Week);
        }

        var newIn = PhilippineTime.ToUtc(input.NewTimeIn.Value);                  // entered in Philippine time
        var newOut = PhilippineTime.ToUtc(input.NewTimeOut.Value);

        var errors = TimeLogCalculator.ValidateAdjustment(newIn, newOut, input.Remarks);
        if (errors.Count > 0)                                                     // E-007, TS-23
        {
            TempData["Error"] = errors[0].Message;
            return ReviewRedirect(input.Week);
        }

        TimeLogCalculator.ApplyAdjustment(log, newIn, newOut);
        log.SupervisorRemarks = input.Remarks!.Trim();
        await _db.SaveChangesAsync();

        TempData["Success"] = "Log adjusted. The original times are kept and the hours were recomputed.";
        return ReviewRedirect(input.Week);
    }

    // =====================================================================
    // COORDINATOR (read-only)
    // =====================================================================

    // Route: /TimeLogs/Student/{id}  where id = the PlacementId (the monitoring page links here).
    [Authorize(Roles = Roles.Coordinator)]
    [HttpGet]
    public async Task<IActionResult> Student(int id)
    {
        var placement = await _db.Placements.FirstOrDefaultAsync(p => p.PlacementId == id);
        if (placement is null) return NotFound();

        var student = await _db.Users.FirstOrDefaultAsync(u => u.Id == placement.StudentId);
        var supervisor = await _db.Users.FirstOrDefaultAsync(u => u.Id == placement.SupervisorId);
        var logs = await _db.TimeLogs.Where(l => l.PlacementId == placement.PlacementId).ToListAsync();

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
        _db.Placements.FirstOrDefaultAsync(p =>
            p.StudentId == studentId && p.Status == PlacementStatus.Active);

    private async Task<(TimeLog? Log, Placement? Placement)> LoadLogWithPlacementAsync(int logId)
    {
        var log = await _db.TimeLogs.FirstOrDefaultAsync(l => l.LogId == logId);
        if (log is null) return (null, null);

        var placement = await _db.Placements.FirstOrDefaultAsync(p => p.PlacementId == log.PlacementId);
        return (log, placement);
    }

    private Task<string?> GetCompanyNameAsync(int companyId) =>
        _db.Companies.Where(c => c.CompanyId == companyId).Select(c => (string?)c.Name).FirstOrDefaultAsync();

    // The page-load check for the Open logs inside a scope (a placement, or all of one supervisor's students).
    private async Task ApplyPageLoadChecksAsync(Expression<Func<TimeLog, bool>> scope)
    {
        var open = await _db.TimeLogs.Where(l => l.Status == LogStatus.Open).Where(scope).ToListAsync();
        var now = DateTime.UtcNow;
        var changed = false;
        foreach (var log in open)
            if (TimeLogCalculator.ApplyPageLoadChecks(log, now)) changed = true;
        if (changed) await _db.SaveChangesAsync();
    }

    // MS-007: an approval may bring the student to the required hours. D's service then marks the placement Completed.
    private async Task RefreshCompletionAsync(Placement placement)
    {
        await _progress.RefreshCompletionAsync(placement.PlacementId);
        await _db.Entry(placement).ReloadAsync();
    }

    // Students may edit the tasks of Pending or Rejected logs only.
    private IActionResult? CheckTasksEditable(TimeLog log)
    {
        if (log.Status == LogStatus.Approved)
        {
            TempData["Error"] = ErrorMessages.ApprovedLogLocked;                  // E-008
            return RedirectToAction(nameof(Index));
        }
        if (log.Status == LogStatus.Open)
        {
            TempData["Error"] = "You are still clocked in. Clock out to enter your tasks done.";
            return RedirectToAction(nameof(Index));
        }
        return null;
    }

    private IActionResult ReviewRedirect(DateTime? week) =>
        RedirectToAction(nameof(Review), new { week = week?.ToString("yyyy-MM-dd") });

    private static TaskEditViewModel ToTaskModel(TimeLog log) => new()
    {
        LogId = log.LogId,
        LogDate = log.LogDate,
        Status = log.Status,
        SupervisorRemarks = log.SupervisorRemarks,
        TasksDone = log.TasksDone
    };

    private static void Fill(TimeLogListItem item, TimeLog l)
    {
        item.LogId = l.LogId;
        item.LogDate = l.LogDate;
        item.TimeIn = l.TimeIn;
        item.TimeOut = l.TimeOut;
        item.BreakMinutes = l.BreakMinutes;
        item.Hours = l.Hours;
        item.TasksDone = l.TasksDone;
        item.Status = l.Status;
        item.IsFlagged = l.IsFlagged;
        item.FlagReason = l.FlagReason;
        item.IsAdjusted = l.IsAdjusted;
        item.OriginalTimeIn = l.OriginalTimeIn;
        item.OriginalTimeOut = l.OriginalTimeOut;
        item.SupervisorRemarks = l.SupervisorRemarks;
        item.ReviewedAt = l.ReviewedAt;
    }

    private static TimeLogListItem ToItem(TimeLog l)
    {
        var item = new TimeLogListItem();
        Fill(item, l);
        return item;
    }

    private static ReviewLogItem ToReviewItem(TimeLog l, string studentName, string? studentNumber, string companyName)
    {
        var item = new ReviewLogItem
        {
            StudentName = studentName,
            StudentNumber = studentNumber,
            CompanyName = companyName
        };
        Fill(item, l);
        return item;
    }
}
