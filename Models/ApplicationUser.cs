using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace OjtMonitoringSystem.Models;

public class ApplicationUser : IdentityUser
{
    [Required, MaxLength(100)]
    public string FullName { get; set; } = null!;

    [MaxLength(20)]
    public string? StudentNumber { get; set; }      // students only, unique

    [MaxLength(50)]
    public string? Program { get; set; }            // students only

    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; } = true;

    public int? CompanyId { get; set; }
    public Company? Company { get; set; }

    public ICollection<Placement> StudentPlacements { get; set; } = new List<Placement>();
    public ICollection<Placement> SupervisorPlacements { get; set; } = new List<Placement>();
}
