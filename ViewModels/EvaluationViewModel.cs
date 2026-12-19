using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace OjtMonitoringSystem.ViewModels;

// Supervisor's evaluation form (MS-009): five ratings from 1 to 5 plus comments.
// NOTE: the five rating names below are a guess. Rename them to match
// the Evaluation entity in Models/Evaluation.cs and the FSD.
public class EvaluationViewModel
{
    public int PlacementId { get; set; }

    // Shown on the page, not typed by the user
    [ValidateNever]
    public string StudentName { get; set; } = "";

    [ValidateNever]
    public string CompanyName { get; set; } = "";

    [Range(1, 5, ErrorMessage = "Please choose a rating from 1 to 5.")]
    public int Punctuality { get; set; }

    [Range(1, 5, ErrorMessage = "Please choose a rating from 1 to 5.")]
    [Display(Name = "Work quality")]
    public int WorkQuality { get; set; }

    [Range(1, 5, ErrorMessage = "Please choose a rating from 1 to 5.")]
    public int Initiative { get; set; }

    [Range(1, 5, ErrorMessage = "Please choose a rating from 1 to 5.")]
    public int Teamwork { get; set; }

    [Range(1, 5, ErrorMessage = "Please choose a rating from 1 to 5.")]
    public int Communication { get; set; }

    [MaxLength(500)]
    public string? Comments { get; set; }

    // Average of the five ratings, rounded to 2 decimals.
    // Always calculated on the server, never typed in.
    public decimal GetAverage()
    {
        decimal total = Punctuality + WorkQuality + Initiative + Teamwork + Communication;
        return Math.Round(total / 5, 2, MidpointRounding.AwayFromZero);
    }
}
