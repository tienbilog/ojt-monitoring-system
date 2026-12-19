using System.ComponentModel.DataAnnotations;

namespace OjtMonitoringSystem.ViewModels;

// A view model is the data a form (page) needs.
// The [attributes] in square brackets are validation rules.
public class CompanyViewModel
{
    // 0 when creating a new company
    public int CompanyId { get; set; }

    [Required(ErrorMessage = "Company name is required.")]
    [MaxLength(150)]
    [Display(Name = "Company name")]
    public string Name { get; set; } = "";

    [MaxLength(250)]
    public string? Address { get; set; }

    [MaxLength(100)]
    [Display(Name = "Contact person")]
    public string? ContactPerson { get; set; }

    [EmailAddress]
    [MaxLength(256)]
    [Display(Name = "Contact email")]
    public string? ContactEmail { get; set; }

    // Only these three words are allowed
    [Required]
    [RegularExpression("Pending|Signed|Expired", ErrorMessage = "Invalid MOA status.")]
    [Display(Name = "MOA status")]
    public string MoaStatus { get; set; } = "Pending";
}
