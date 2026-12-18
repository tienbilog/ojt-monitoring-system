using System.ComponentModel.DataAnnotations;
using OjtMonitoringSystem.Constants;

namespace OjtMonitoringSystem.Models;

public class Company
{
    public int CompanyId { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = null!;

    [MaxLength(250)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? ContactPerson { get; set; }

    [MaxLength(256)]
    public string? ContactEmail { get; set; }

    [Required, MaxLength(20)]
    public string MoaStatus { get; set; } = Constants.MoaStatus.Pending;

    public ICollection<Placement> Placements { get; set; } = new List<Placement>();
}
