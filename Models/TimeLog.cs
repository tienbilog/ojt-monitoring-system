using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using OjtMonitoringSystem.Constants;

namespace OjtMonitoringSystem.Models;

public class TimeLog
{
    [Key]
    public int LogId { get; set; }
    public int PlacementId { get; set; }

    [Column(TypeName = "date")] public DateTime LogDate { get; set; }
    [Column(TypeName = "time")] public TimeSpan TimeIn { get; set; }
    [Column(TypeName = "time")] public TimeSpan TimeOut { get; set; }

    public int BreakMinutes { get; set; } = AppLimits.DefaultBreakMinutes;

    // Calculated by the system on save, then stored.
    [Column(TypeName = "decimal(4,2)")] public decimal Hours { get; set; }

    [Required, MaxLength(500)]
    public string TasksDone { get; set; } = null!;

    [Required, MaxLength(20)]
    public string Status { get; set; } = LogStatus.Pending;

    [MaxLength(300)]
    public string? SupervisorRemarks { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public Placement Placement { get; set; } = null!;
}
