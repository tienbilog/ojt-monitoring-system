using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Models;
using OjtMonitoringSystem.Services.Contracts;

namespace OjtMonitoringSystem.Services;

// Owner: Member B. Used by Member C (time logs) and Member D (progress).
// "async / await" means the program waits for the database without freezing.
public class PlacementService : IPlacementService
{
    private readonly ApplicationDbContext _db;

    // ASP.NET gives us the database automatically (dependency injection)
    public PlacementService(ApplicationDbContext db)
    {
        _db = db;
    }

    // The student's current Active placement, or null if they have none.
    // The company and supervisor come with it, ready to show on a page.
    public async Task<Placement?> GetActivePlacementForStudentAsync(string studentId)
    {
        Placement? placement = await _db.Placements
            .Include(p => p.Company)
            .Include(p => p.Supervisor)
            .FirstOrDefaultAsync(p => p.StudentId == studentId
                                      && p.Status == PlacementStatus.Active);

        return placement;
    }

    // The placement a student can still see and report on: the Active one,
    // otherwise the latest Completed one. Cancelled placements are never returned.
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

    // Every placement assigned to this supervisor (Active, Completed and Cancelled).
    // Filter by Status on your side if you only want some of them.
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

    // true when this placement is assigned to this supervisor.
    // Use it for the ownership check (authorization checklist, Rule 2).
    public async Task<bool> SupervisorOwnsPlacementAsync(string supervisorId, int placementId)
    {
        bool owns = await _db.Placements
            .AnyAsync(p => p.PlacementId == placementId && p.SupervisorId == supervisorId);

        return owns;
    }
}
