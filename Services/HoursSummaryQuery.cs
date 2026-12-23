using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Services.Contracts;

namespace OjtMonitoringSystem.Services;

public class HoursSummaryQuery : IHoursSummaryQuery
{
    private readonly ApplicationDbContext _db;

    public HoursSummaryQuery(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<HoursSummaryRow>> GetRowsAsync(int? companyId = null, string? status = null, string? search = null)
    {
        var open = await _db.TimeLogs.Where(l => l.Status == LogStatus.Open).ToListAsync();
        foreach (var log in open)
            TimeLogCalculator.ApplyPageLoadChecks(log, DateTime.UtcNow);
        await _db.SaveChangesAsync();

        var query = _db.Placements
            .Include(p => p.Student)
            .Include(p => p.Company)
            .Include(p => p.TimeLogs)
            .AsQueryable();

        if (companyId.HasValue)
            query = query.Where(p => p.CompanyId == companyId.Value);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(p => p.Status == status);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.Student.FullName.ToLower().Contains(term) ||
                p.Company.Name.ToLower().Contains(term));
        }

        var placements = await query.ToListAsync();
        var rows = new List<HoursSummaryRow>();
        var today = PhilippineTime.Today;

        foreach (var p in placements)
        {
            decimal approved = ProgressCalculator.SumApprovedHours(p.TimeLogs);

            decimal required = p.RequiredHours;
            decimal remaining = ProgressCalculator.GetRemainingHours(required, approved);
            decimal percent = ProgressCalculator.GetPercentComplete(required, approved);

            bool isBehind = false;
            if (p.Status == PlacementStatus.Active)
            {
                isBehind = ProgressCalculator.IsBehindSchedule(
                    required, approved, p.StartDate, p.EndDate, today);
            }

            rows.Add(new HoursSummaryRow(
                p.PlacementId,
                p.Student.FullName,
                p.CompanyId,
                p.Company.Name,
                p.StartDate,
                p.EndDate,
                required,
                Math.Round(approved, 2),
                remaining,
                percent,
                p.Status,
                isBehind));
        }

        return rows;
    }

    public async Task<Dictionary<int, string>> GetCompaniesAsync()
    {
        return await _db.Companies
            .OrderBy(c => c.Name)
            .ToDictionaryAsync(c => c.CompanyId, c => c.Name);
    }
}