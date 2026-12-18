using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using OjtMonitoringSystem.Constants;

namespace OjtMonitoringSystem.Models;

public class Placement
{
    public int PlacementId { get; set; }

    [Required] public string StudentId { get; set; } = null!;
    [Required] public string SupervisorId { get; set; } = null!;
    public int CompanyId { get; set; }

    [Column(TypeName = "date")] public DateTime StartDate { get; set; }
    [Column(TypeName = "date")] public DateTime EndDate { get; set; }

    [Column(TypeName = "decimal(5,1)")]
    public decimal RequiredHours { get; set; } = AppLimits.DefaultRequiredHours;

    [Required, MaxLength(20)]
    public string Status { get; set; } = PlacementStatus.Active;

    public ApplicationUser Student { get; set; } = null!;
    public ApplicationUser Supervisor { get; set; } = null!;
    public Company Company { get; set; } = null!;
    public ICollection<TimeLog> TimeLogs { get; set; } = new List<TimeLog>();
    public ICollection<WeeklyReport> WeeklyReports { get; set; } = new List<WeeklyReport>();
    public Evaluation? Evaluation { get; set; }
}
