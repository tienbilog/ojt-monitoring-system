using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Services;

namespace OjtMonitoringSystem.ViewModels;
public class PlacementViewModel
{
        public int PlacementId { get; set; }

    [Required(ErrorMessage = "Please select a student.")]
    [Display(Name = "Student")]
    public string StudentId { get; set; } = "";

    [Required(ErrorMessage = "Please select a supervisor.")]
    [Display(Name = "Supervisor")]
    public string SupervisorId { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Please select a company.")]
    [Display(Name = "Company")]
    public int CompanyId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Start date")]
    public DateTime StartDate { get; set; } = PhilippineTime.Today;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "End date")]
    public DateTime EndDate { get; set; } = PhilippineTime.Today.AddMonths(3);

    [Range(0.1, 9999.9, ErrorMessage = "Required hours must be greater than 0.")]
    [Display(Name = "Required hours")]
    public decimal RequiredHours { get; set; } = AppLimits.DefaultRequiredHours;

    public string Status { get; set; } = "Active";

    [ValidateNever]
    public List<SelectListItem> Students { get; set; } = new List<SelectListItem>();

    [ValidateNever]
    public List<SelectListItem> Supervisors { get; set; } = new List<SelectListItem>();

    [ValidateNever]
    public List<SelectListItem> Companies { get; set; } = new List<SelectListItem>();

    public bool IsEndDateValid()
    {
        return EndDate.Date > StartDate.Date;
    }
}

// One row in the Placements list page
public class PlacementListItemViewModel
{
    public int PlacementId { get; set; }
    public string StudentName { get; set; } = "";
    public string SupervisorName { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal RequiredHours { get; set; }
    public string Status { get; set; } = "";
}
