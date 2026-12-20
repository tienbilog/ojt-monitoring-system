using System.ComponentModel.DataAnnotations;

namespace OjtMonitoringSystem.ViewModels;

public class EvaluationViewModel
{
    public int PlacementId { get; set; }
    public string? StudentName { get; set; }
    public string? CompanyName { get; set; }

    [Range(1, 5)]
    public int Punctuality { get; set; } = 5;

    [Range(1, 5)]
    public int WorkQuality { get; set; } = 5;

    [Range(1, 5)]
    public int Initiative { get; set; } = 5;

    [Range(1, 5)]
    public int Teamwork { get; set; } = 5;

    [Range(1, 5)]
    public int Professionalism { get; set; } = 5;

    [MaxLength(500)]
    public string? Comments { get; set; }

    public decimal AverageScore { get; set; }

    public decimal GetAverage()
    {
        return Math.Round(
            (Punctuality + WorkQuality + Initiative + Teamwork + Professionalism) / 5m, 2);
    }
}