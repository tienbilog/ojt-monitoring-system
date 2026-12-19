using System.ComponentModel.DataAnnotations;
using System.Globalization;
using OjtMonitoringSystem.Constants;

namespace OjtMonitoringSystem.ViewModels;

// ---------- Student: file / edit a daily time log (MS-005) ----------

public class TimeLogFormViewModel
{
    /// <summary>Null when creating. For editing, use the route id and re-load the log; never trust this value.</summary>
    public int? LogId { get; set; }

    [Required(ErrorMessage = "{0} is required.")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Date")]
    public DateTime? LogDate { get; set; }

    [Required(ErrorMessage = "{0} is required.")]
    [DataType(DataType.Time)]
    [DisplayFormat(DataFormatString = "{0:hh\\:mm}", ApplyFormatInEditMode = true)]
    [Display(Name = "Time in")]
    public TimeSpan? TimeIn { get; set; }

    [Required(ErrorMessage = "{0} is required.")]
    [DataType(DataType.Time)]
    [DisplayFormat(DataFormatString = "{0:hh\\:mm}", ApplyFormatInEditMode = true)]
    [Display(Name = "Time out")]
    public TimeSpan? TimeOut { get; set; }

    // 60 = the FSD default break (BreakMinutes default 60).
    [Required(ErrorMessage = "{0} is required.")]
    [Display(Name = "Break (minutes)")]
    public int? BreakMinutes { get; set; } = 60;

    [Required(ErrorMessage = "{0} is required.")]
    [MaxLength(500)]
    [Display(Name = "Tasks done")]
    public string TasksDone { get; set; } = string.Empty;

    // ---- Context shown on the page. Set by the controller; NOT trusted when posted back. ----
    public string? Status { get; set; }
    public string? SupervisorRemarks { get; set; }
    public string? PlacementLabel { get; set; }
    public DateTime? PlacementStart { get; set; }
    public DateTime? PlacementEnd { get; set; }
}

// ---------- One row of a log table (used by student, supervisor and coordinator pages) ----------

public class TimeLogListItem
{
    public int LogId { get; set; }
    public DateTime LogDate { get; set; }
    public TimeSpan TimeIn { get; set; }
    public TimeSpan TimeOut { get; set; }
    public int BreakMinutes { get; set; }
    public decimal Hours { get; set; }
    public string TasksDone { get; set; } = string.Empty;
    public string Status { get; set; } = LogStatus.Pending;
    public string? SupervisorRemarks { get; set; }
    public DateTime? ReviewedAt { get; set; }

    /// <summary>Only Pending or Rejected logs may be edited. Approved logs are locked (E-010).</summary>
    public bool CanEdit => Status == LogStatus.Pending || Status == LogStatus.Rejected;

    public string TimeRange => $"{FormatTime(TimeIn)} \u2013 {FormatTime(TimeOut)}";

    public static string FormatTime(TimeSpan time) =>
        DateTime.Today.Add(time).ToString("h:mm tt", CultureInfo.InvariantCulture);
}

public class TimeLogTableViewModel
{
    public List<TimeLogListItem> Items { get; set; } = new();
    /// <summary>Show the Edit button (students only; the coordinator view is read-only).</summary>
    public bool AllowEdit { get; set; }
}

// ---------- Student: my logs ----------

public class StudentTimeLogsViewModel
{
    public bool HasActivePlacement { get; set; }
    public string? PlacementLabel { get; set; }
    public DateTime? PlacementStart { get; set; }
    public DateTime? PlacementEnd { get; set; }
    public List<TimeLogListItem> Items { get; set; } = new();

    // Only Approved logs count toward progress (MS-007).
    public decimal ApprovedHours => Items.Where(i => i.Status == LogStatus.Approved).Sum(i => i.Hours);
    public decimal PendingHours => Items.Where(i => i.Status == LogStatus.Pending).Sum(i => i.Hours);
    public decimal RejectedHours => Items.Where(i => i.Status == LogStatus.Rejected).Sum(i => i.Hours);
}

// ---------- Supervisor: review (MS-006) ----------

public class ReviewLogItem : TimeLogListItem
{
    public string StudentName { get; set; } = string.Empty;
    public string? StudentNumber { get; set; }
    public string CompanyName { get; set; } = string.Empty;
}

public class ReviewViewModel
{
    public List<ReviewLogItem> Items { get; set; } = new();
    /// <summary>Pending (default), Approved, Rejected, or "All".</summary>
    public string Status { get; set; } = LogStatus.Pending;
    public int PendingCount { get; set; }
}

/// <summary>Posted by the Reject dialog. A remark is required (E-009).</summary>
public class RejectLogInput
{
    public int LogId { get; set; }

    [Required(ErrorMessage = ErrorMessages.RemarksRequiredOnReject)]
    [MaxLength(300)]
    public string? Remarks { get; set; }
}

// ---------- Coordinator: one student's logs, read-only ----------

public class CoordinatorStudentLogsViewModel
{
    public int PlacementId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string? StudentNumber { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string SupervisorName { get; set; } = string.Empty;
    public DateTime PlacementStart { get; set; }
    public DateTime PlacementEnd { get; set; }
    public decimal RequiredHours { get; set; }
    public string PlacementStatus { get; set; } = string.Empty;
    public List<TimeLogListItem> Items { get; set; } = new();

    public decimal ApprovedHours => Items.Where(i => i.Status == LogStatus.Approved).Sum(i => i.Hours);
    public decimal PendingHours => Items.Where(i => i.Status == LogStatus.Pending).Sum(i => i.Hours);
}
