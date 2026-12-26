using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Models;
using OjtMonitoringSystem.Services.Contracts;

namespace OjtMonitoringSystem.Services;

public class PlacementService : IPlacementService
{
    private readonly ApplicationDbContext _db;
    public PlacementService(ApplicationDbContext db)
    {
        _db = db;
    }
    public async Task<Placement?> GetActivePlacementForStudentAsync(string studentId)
    {
        Placement? placement = await _db.Placements
            .Include(p => p.Company)
            .Include(p => p.Supervisor)
            .FirstOrDefaultAsync(p => p.StudentId == studentId
                                      && p.Status == PlacementStatus.Active);

        return placement;
    }

    public async Task<Placement?> GetStudentViewPlacementAsync(string studentId)
    {
        Placement? active = await GetActivePlacementForStudentAsync(studentId);
        if (active != null)
        {
            return active;
        }

        return await _db.Placements
            .Include(p => p.Company)
            .Include(p => p.Supervisor)
            .Where(p => p.StudentId == studentId && p.Status == PlacementStatus.Completed)
            .OrderByDescending(p => p.EndDate)
            .FirstOrDefaultAsync();
    }

    public async Task<List<Placement>> GetPlacementsForSupervisorAsync(string supervisorId)
    {
        List<Placement> placements = await _db.Placements
            .Include(p => p.Student)
            .Include(p => p.Company)
            .Where(p => p.SupervisorId == supervisorId)
            .OrderBy(p => p.Student.FullName)
            .ToListAsync();

        return placements;
    }

    public async Task<bool> SupervisorOwnsPlacementAsync(string supervisorId, int placementId)
    {
        bool owns = await _db.Placements
            .AnyAsync(p => p.PlacementId == placementId && p.SupervisorId == supervisorId);

        return owns;
    }
}
