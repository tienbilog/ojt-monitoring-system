using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Models;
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
        decimal approved = SumApproved(placement);

        // A placement that already has the required hours is Completed (FSD data flow, step 6).
        // Doing this here as well means it also corrects itself when the hours were not reached through
        // an approval (seeded data, or the coordinator lowered the required hours).
        await CompleteIfDoneAsync(placement, approved);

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

        await CompleteIfDoneAsync(placement, SumApproved(placement));
    }

    // Only Approved logs count toward progress (MS-007).
    private static decimal SumApproved(Placement placement) =>
        placement.TimeLogs
            .Where(l => l.Status == LogStatus.Approved)
            .Sum(l => (decimal?)l.Hours) ?? 0m;

    // Marks an Active placement Completed once approved hours reach the required hours.
    private async Task CompleteIfDoneAsync(Placement placement, decimal approved)
    {
        if (placement.Status != PlacementStatus.Active) return;
        if (placement.RequiredHours <= 0) return;

        if (approved >= placement.RequiredHours)
        {
            placement.Status = PlacementStatus.Completed;
            await _db.SaveChangesAsync();
        }
    }
}