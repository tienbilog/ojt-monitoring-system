using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OjtMonitoringSystem.Models;

public class Evaluation
{
    public int EvaluationId { get; set; }
    public int PlacementId { get; set; }

    public byte Punctuality { get; set; }
    public byte WorkQuality { get; set; }
    public byte Initiative { get; set; }
    public byte Teamwork { get; set; }
    public byte Professionalism { get; set; }

    // Calculated on save (mean of the five ratings), then stored.
    [Column(TypeName = "decimal(3,2)")] public decimal AverageScore { get; set; }

    [MaxLength(500)] public string? Comments { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    public Placement Placement { get; set; } = null!;
}
