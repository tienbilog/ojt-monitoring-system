using System.ComponentModel.DataAnnotations;
using OjtMonitoringSystem.Constants;

namespace OjtMonitoringSystem.ViewModels;

public class AccountListItem
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string? StudentNumber { get; set; }
    public string? Program { get; set; }
    public bool IsActive { get; set; }
}

public class AccountIndexViewModel
{
    public List<AccountListItem> Items { get; set; } = new();
    public string? Role { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public int ActiveStudents { get; set; }
    public int MaxActiveStudents { get; set; }
}

public class CreateAccountViewModel
{
    [Required(ErrorMessage = "{0} is required.")]
    [MaxLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [MaxLength(256)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} is required.")]
    [Display(Name = "Role")]
    public string Role { get; set; } = Roles.Student;

    [MaxLength(20)]
    [Display(Name = "Student number")]
    public string? StudentNumber { get; set; }

    [MaxLength(50)]
    [Display(Name = "Program")]
    public string? Program { get; set; }

    [Display(Name = "Company")]
    public int? CompanyId { get; set; }
}

public class EditAccountViewModel
{
    public string Id { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public bool IsStudent { get; set; }

    [Required(ErrorMessage = "{0} is required.")]
    [MaxLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [MaxLength(256)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [MaxLength(20)]
    [Display(Name = "Student number")]
    public string? StudentNumber { get; set; }

    [MaxLength(50)]
    [Display(Name = "Program")]
    public string? Program { get; set; }

    [Display(Name = "Company")]
    public int? CompanyId { get; set; }
}

public class AccountCreatedViewModel
{
    public string Title { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
