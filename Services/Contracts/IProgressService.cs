namespace OjtMonitoringSystem.Services.Contracts;

public record ProgressResult(decimal ApprovedHours, decimal RemainingHours, decimal PercentComplete);

// Owner: Member D. Used by C (after approve), B and D.
public interface IProgressService
{
    // Counts Approved logs only. Remaining = Required - Approved. Percent is capped at 100.
    Task<ProgressResult> GetProgressAsync(int placementId);

    // Marks the placement Completed when approved hours reach required hours.
    Task RefreshCompletionAsync(int placementId);
}
