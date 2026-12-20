namespace OjtMonitoringSystem.Services.Contracts;

public record HoursSummaryRow(
    int PlacementId,
    string StudentName,
    int CompanyId,
    string CompanyName,
    DateTime StartDate,
    DateTime EndDate,
    decimal RequiredHours,
    decimal ApprovedHours,
    decimal RemainingHours,
    decimal PercentComplete,
    string Status,
    bool IsBehindSchedule);

public interface IHoursSummaryQuery
{
    Task<List<HoursSummaryRow>> GetRowsAsync(int? companyId = null, string? status = null, string? search = null);
    Task<Dictionary<int, string>> GetCompaniesAsync();
}