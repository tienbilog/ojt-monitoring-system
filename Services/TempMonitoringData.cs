using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Services;

// TEMPORARY: fake data so the pages work before the database exists.
// DELETE THIS FILE after Sync 1, when IProgressService and
// IHoursSummaryQuery read the real database.
public static class TempMonitoringData
{
    // Pretend the logged-in student has placement 1
    public const int CurrentStudentPlacementId = 1;

    // Pretend the logged-in supervisor is assigned to these placements
    public static List<int> SupervisorPlacementIds = new List<int> { 1, 3, 4 };

    // Same filter logic that the real IHoursSummaryQuery will use.
    // Filters work together: a row must pass every filter that is filled in.
    public static List<HoursSummaryRowViewModel> GetRows(int? companyId, string? status, string? search)
    {
        List<HoursSummaryRowViewModel> result = new List<HoursSummaryRowViewModel>();

        foreach (HoursSummaryRowViewModel row in BuildAllRows())
        {
            if (companyId.HasValue && row.CompanyId != companyId.Value)
            {
                continue;   // wrong company, skip this row
            }

            if (!string.IsNullOrWhiteSpace(status) && row.Status != status)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(search)
                && !row.StudentName.ToLower().Contains(search.Trim().ToLower()))
            {
                continue;
            }

            result.Add(row);
        }

        return result;
    }

    // id -> name, used for the Company dropdown
    public static Dictionary<int, string> Companies = new Dictionary<int, string>
    {
        { 1, "Acme Software" },
        { 2, "Bright Logistics" },
        { 3, "Cebu Print Works" }
    };

    private static List<HoursSummaryRowViewModel> BuildAllRows()
    {
        List<HoursSummaryRowViewModel> rows = new List<HoursSummaryRowViewModel>();

        rows.Add(BuildRow(1, "Maria Santos", 1, "Active", new DateTime(2026, 9, 1), new DateTime(2026, 12, 31), 300, 120));
        rows.Add(BuildRow(2, "Juan Dela Cruz", 2, "Completed", new DateTime(2026, 3, 1), new DateTime(2026, 6, 15), 300, 300));
        rows.Add(BuildRow(3, "Ana Reyes", 3, "Active", new DateTime(2026, 11, 1), new DateTime(2027, 2, 15), 300, 130));
        rows.Add(BuildRow(4, "Ben Torres", 1, "Completed", new DateTime(2026, 2, 1), new DateTime(2026, 5, 15), 300, 300));
        rows.Add(BuildRow(5, "Carla Mendoza", 2, "Cancelled", new DateTime(2026, 8, 1), new DateTime(2026, 11, 15), 300, 40));

        return rows;
    }

    private static HoursSummaryRowViewModel BuildRow(int placementId, string student, int companyId,
        string status, DateTime start, DateTime end, decimal required, decimal approved)
    {
        HoursSummaryRowViewModel row = new HoursSummaryRowViewModel();
        row.PlacementId = placementId;
        row.StudentName = student;
        row.CompanyId = companyId;
        row.CompanyName = Companies[companyId];
        row.Status = status;
        row.StartDate = start;
        row.EndDate = end;
        row.RequiredHours = required;
        row.ApprovedHours = approved;
        row.RemainingHours = ProgressCalculator.GetRemainingHours(required, approved);
        row.PercentComplete = ProgressCalculator.GetPercentComplete(required, approved);

        // Only Active placements can be behind schedule
        if (status == "Active")
        {
            row.IsBehindSchedule = ProgressCalculator.IsBehindSchedule(required, approved, start, end, DateTime.Today);
        }

        return row;
    }
}
