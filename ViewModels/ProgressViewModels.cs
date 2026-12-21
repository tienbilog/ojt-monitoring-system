using Microsoft.AspNetCore.Mvc.Rendering;

namespace OjtMonitoringSystem.ViewModels;

// One row of hours data. Used by the coordinator table, the supervisor
// student list and the CSV export, so all three always show the same numbers.
public class HoursSummaryRowViewModel
{
    public int PlacementId { get; set; }
    public string StudentName { get; set; } = "";
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal RequiredHours { get; set; }
    public decimal ApprovedHours { get; set; }
    public decimal RemainingHours { get; set; }
    public decimal PercentComplete { get; set; }
    public bool IsBehindSchedule { get; set; }

    public bool HasEvaluation { get; set; }
}

// Student dashboard: approved, remaining, percent, progress bar (MS-007)
public class StudentProgressViewModel
{
    // false when the student has no placement yet
    public bool HasPlacement { get; set; }

    public string CompanyName { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal RequiredHours { get; set; }
    public decimal ApprovedHours { get; set; }
    public decimal RemainingHours { get; set; }
    public decimal PercentComplete { get; set; }
    public bool IsBehindSchedule { get; set; }
}

// Coordinator monitoring page: the filters plus the table rows (MS-010)
public class MonitoringViewModel
{
    // Filter values (they come from the address bar, e.g. ?status=Active)
    public int? CompanyId { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }

    // Dropdown choices for the Company filter
    public List<SelectListItem> Companies { get; set; } = new List<SelectListItem>();

    // The table
    public List<HoursSummaryRowViewModel> Rows { get; set; } = new List<HoursSummaryRowViewModel>();
}
