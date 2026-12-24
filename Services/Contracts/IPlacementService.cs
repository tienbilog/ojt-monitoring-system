using OjtMonitoringSystem.Models;

namespace OjtMonitoringSystem.Services.Contracts;

// Owner: Member B. Used by C and D.
public interface IPlacementService
{
    Task<Placement?> GetActivePlacementForStudentAsync(string studentId);
    Task<Placement?> GetStudentViewPlacementAsync(string studentId);
    Task<List<Placement>> GetPlacementsForSupervisorAsync(string supervisorId);
    Task<bool> SupervisorOwnsPlacementAsync(string supervisorId, int placementId);
}
