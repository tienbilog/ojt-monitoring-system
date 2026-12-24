using System.ComponentModel.DataAnnotations;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Services;

namespace OjtMonitoringSystem.ViewModels;

// FSD v1.1 time-log screens. Times are UTC in the database; the *Local properties are for display.

public class TimeLogListItem
{
    public int LogId { get; set; }
    public DateTime LogDate { get; set; }
    public DateTime TimeIn { get; set; }
    public DateTime? TimeOut { get; set; }
    public int BreakMinutes { get; set; }
    public decimal? Hours { get; set; }
    public string TasksDone { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsFlagged { get; set; }
    public string? FlagReason { get; set; }
    public bool IsAdjusted { get; set; }
    public DateTime? OriginalTimeIn { get; set; }
    public DateTime? OriginalTimeOut { get; set; }
    public string? SupervisorRemarks { get; set; }
    public DateTime? ReviewedAt { get; set; }

    public DateTime TimeInLocal => PhilippineTime.ToLocal(TimeIn);
    public DateTime? TimeOutLocal => TimeOut is null ? null : PhilippineTime.ToLocal(TimeOut.Value);
    public DateTime? OriginalTimeInLocal => OriginalTimeIn is null ? null : PhilippineTime.ToLocal(OriginalTimeIn.Value);
    public DateTime? OriginalTimeOutLocal => OriginalTimeOut is null ? null : PhilippineTime.ToLocal(OriginalTimeOut.Value);

    public string FlagText => FlagReason switch
    {
        FlagReasons.LongShift => "Long shift: hours may not be accurate.",
        FlagReasons.AutoClosed => "Closed automatically after 24 hours.",
        _ => string.Empty
    };
}

public class ReviewLogItem : TimeLogListItem
{
    public string StudentName { get; set; } = string.Empty;
    public string? StudentNumber { get; set; }
    public string CompanyName { get; set; } = string.Empty;
}

public class StudentTimeLogsViewModel
{
    public bool HasPlacement { get; set; }
    public bool IsCompleted { get; set; }
    public string? PlacementLabel { get; set; }
    public DateTime PlacementStart { get; set; }
    public DateTime PlacementEnd { get; set; }
    public bool HasLogToday { get; set; }
    public TimeLogListItem? OpenLog { get; set; }
    public List<TimeLogListItem> Items { get; set; } = new();
}

// The only thing a student can edit on a log (FSD 9.1: times cannot be edited).
public class TaskEditViewModel
{
    public int LogId { get; set; }
    public DateTime LogDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? SupervisorRemarks { get; set; }

    [Required(ErrorMessage = "Tasks done is required.")]
    [MaxLength(500)]
    [Display(Name = "Tasks done")]
    public string TasksDone { get; set; } = string.Empty;
}

public class ReviewViewModel
{
    public DateTime WeekStart { get; set; }
    public DateTime WeekEnd => WeekStart.AddDays(6);
    public DateTime PrevWeek => WeekStart.AddDays(-7);
    public DateTime NextWeek => WeekStart.AddDays(7);
    public int PendingCount { get; set; }          // pending logs in all weeks
    public int ApprovableCount { get; set; }       // pending, unflagged, in this week
    public int FlaggedPendingCount { get; set; }   // pending, flagged, in this week
    public List<ReviewLogItem> Items { get; set; } = new();
}

public class RejectLogInput
{
    public int LogId { get; set; }
    public DateTime? Week { get; set; }

    [Required(ErrorMessage = "Remarks are required when rejecting or adjusting a time log.")]
    [MaxLength(300)]
    public string? Remarks { get; set; }
}

public class AdjustLogInput
{
    public int LogId { get; set; }
    public DateTime? Week { get; set; }

    // Philippine time, from <input type="datetime-local">
    public DateTime? NewTimeIn { get; set; }
    public DateTime? NewTimeOut { get; set; }

    [MaxLength(300)]
    public string? Remarks { get; set; }
}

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
}
