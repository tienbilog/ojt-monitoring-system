using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Services.Contracts;

namespace OjtMonitoringSystem.Services;

public class ProgressService : IProgressService
{
    private readonly ApplicationDbContext _db;

    public ProgressService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<ProgressResult> GetProgressAsync(int placementId)
    {
        var placement = await _db.Placements
            .Include(p => p.TimeLogs)
            .FirstOrDefaultAsync(p => p.PlacementId == placementId);

        if (placement is null)
            return new ProgressResult(0, 0, 0);

        // SQLite cannot sum decimals in a query — sum in memory
        decimal approved = placement.TimeLogs
            .Where(l => l.Status == LogStatus.Approved)
            .Sum(l => (decimal?)l.Hours) ?? 0m;

        decimal required = placement.RequiredHours;
        decimal remaining = ProgressCalculator.GetRemainingHours(required, approved);
        decimal percent = ProgressCalculator.GetPercentComplete(required, approved);

        return new ProgressResult(approved, remaining, percent);
    }

    public async Task RefreshCompletionAsync(int placementId)
    {
        var placement = await _db.Placements
            .Include(p => p.TimeLogs)
            .FirstOrDefaultAsync(p => p.PlacementId == placementId);

        if (placement is null) return;
        if (placement.Status != PlacementStatus.Active) return;

        decimal approved = placement.TimeLogs
            .Where(l => l.Status == LogStatus.Approved)
            .Sum(l => (decimal?)l.Hours) ?? 0m;

        if (approved >= placement.RequiredHours)
        {
            placement.Status = PlacementStatus.Completed;
            await _db.SaveChangesAsync();
        }
    }
}