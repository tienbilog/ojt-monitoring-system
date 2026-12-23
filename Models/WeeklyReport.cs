using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OjtMonitoringSystem.Models;

public class WeeklyReport
{
    [Key]
    public int ReportId { get; set; }
    public int PlacementId { get; set; }

    [Column(TypeName = "date")] public DateTime WeekStartDate { get; set; }   // Monday

    [Required, MaxLength(2000)]
    public string Summary { get; set; } = null!;

    [MaxLength(1000)] public string? LearningsAndChallenges { get; set; }
    [MaxLength(500)]  public string? SupervisorComment { get; set; }

    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }

    public Placement Placement { get; set; } = null!;
}
