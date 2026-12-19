using OjtMonitoringSystem.Constants;

namespace OjtMonitoringSystem.ViewModels;

// The form itself uses Member B's CompanyViewModel. This file only adds what the pages around it need.

/// <summary>The three allowed MOA statuses, for the dropdown (FSD: Pending, Signed or Expired).</summary>
public static class MoaChoices
{
    public static readonly string[] All = { MoaStatus.Pending, MoaStatus.Signed, MoaStatus.Expired };
}

public class CompanyListItem
{
    public int CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? ContactPerson { get; set; }
    public string? ContactEmail { get; set; }
    public string MoaStatus { get; set; } = string.Empty;
    /// <summary>Students currently on an Active placement at this company.</summary>
    public int ActiveInterns { get; set; }
}

public class CompaniesIndexViewModel
{
    public List<CompanyListItem> Items { get; set; } = new();
    public int MaxCompanies { get; set; }
}
