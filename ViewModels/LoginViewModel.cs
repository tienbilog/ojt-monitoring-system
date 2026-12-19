using System.ComponentModel.DataAnnotations;

namespace OjtMonitoringSystem.ViewModels;

public class LoginViewModel
{
    // "{0} is required." matches the E-003 wording ("{Field} is required.").
    [Required(ErrorMessage = "{0} is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} is required.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;
}
