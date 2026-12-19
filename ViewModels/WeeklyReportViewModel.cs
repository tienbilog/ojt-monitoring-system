using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace OjtMonitoringSystem.ViewModels;

// Student: submit or edit a weekly report
public class WeeklyReportViewModel
{
    // 0 when creating a new report
    public int ReportId { get; set; }

    // The controller sets this from the student's Active placement
    public int PlacementId { get; set; }

    [Required(ErrorMessage = "Week start date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Week start (Monday)")]
    public DateTime WeekStartDate { get; set; }

    [Required(ErrorMessage = "Summary is required.")]
    [MaxLength(2000)]
    public string Summary { get; set; } = "";

    [MaxLength(1000)]
    [Display(Name = "Learnings and challenges")]
    public string? LearningsAndChallenges { get; set; }

    // Shown to the student, but they cannot change it
    public string? SupervisorComment { get; set; }
    public DateTime? SubmittedAt { get; set; }

    // Call in the controller. Returns true if the date is a Monday.
    // Example:
    //   if (!model.IsMonday())
    //       ModelState.AddModelError("WeekStartDate", "Week start must be a Monday.");
    public bool IsMonday()
    {
        return WeekStartDate.DayOfWeek == DayOfWeek.Monday;
    }

    // True once the supervisor has commented. The student can no longer edit.
    public bool IsLocked()
    {
        return !string.IsNullOrWhiteSpace(SupervisorComment);
    }
}

// Supervisor: add a comment to a report
public class WeeklyReportReviewViewModel
{
    public int ReportId { get; set; }

    // Shown above the comment box (read-only).
    // [ValidateNever] because these are not part of the submitted form.
    [ValidateNever]
    public string StudentName { get; set; } = "";

    public DateTime WeekStartDate { get; set; }

    [ValidateNever]
    public string Summary { get; set; } = "";

    public string? LearningsAndChallenges { get; set; }

    [Required(ErrorMessage = "Comment is required.")]
    [MaxLength(500)]
    [Display(Name = "Supervisor comment")]
    public string SupervisorComment { get; set; } = "";
}

// One row in the report list (coordinator and supervisor, read-only)
public class WeeklyReportListItemViewModel
{
    public int ReportId { get; set; }
    public int PlacementId { get; set; }
    public string StudentName { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public DateTime WeekStartDate { get; set; }
    public DateTime SubmittedAt { get; set; }

    // True when the supervisor has saved a comment
    public bool IsReviewed { get; set; }
}
