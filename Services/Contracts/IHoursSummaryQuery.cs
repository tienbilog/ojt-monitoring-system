namespace OjtMonitoringSystem.Services.Contracts;

public record HoursSummaryRow(
    int PlacementId,
    string StudentName,
    string CompanyName,
    decimal RequiredHours,
    decimal ApprovedHours,
    decimal RemainingHours,
    decimal PercentComplete,
    string Status,
    bool IsBehindSchedule);

// Owner: Member D. The dashboard and the CSV export both use this, so their figures match (MS-011).
public interface IHoursSummaryQuery
{
    Task<List<HoursSummaryRow>> GetRowsAsync(int? companyId = null, string? status = null, string? search = null);
}
