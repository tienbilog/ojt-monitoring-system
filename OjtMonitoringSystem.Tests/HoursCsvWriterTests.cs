using OjtMonitoringSystem.Services;
using OjtMonitoringSystem.ViewModels;
using Xunit;

namespace OjtMonitoringSystem.Tests;

public class HoursCsvWriterTests
{
    // Helper: makes one row so each test stays short
    private static HoursSummaryRowViewModel MakeRow(string student, string company)
    {
        HoursSummaryRowViewModel row = new HoursSummaryRowViewModel();
        row.StudentName = student;
        row.CompanyName = company;
        row.RequiredHours = 300;
        row.ApprovedHours = 120;
        row.RemainingHours = 180;
        return row;
    }

    [Fact]
    public void Csv_HasTheHeaderAndTheRightColumns()
    {
        List<HoursSummaryRowViewModel> rows = new List<HoursSummaryRowViewModel>();
        rows.Add(MakeRow("Maria Santos", "Acme Software"));

        string csv = HoursCsvWriter.BuildCsv(rows);
        string[] lines = csv.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal("Student,Company,Required hours,Approved hours,Remaining hours", lines[0]);
        Assert.Equal("Maria Santos,Acme Software,300.0,120.0,180.0", lines[1]);
    }

    [Fact]
    public void Csv_WithNoRows_HasOnlyTheHeader()
    {
        string csv = HoursCsvWriter.BuildCsv(new List<HoursSummaryRowViewModel>());
        string[] lines = csv.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

        Assert.Single(lines);
    }

    [Fact]
    public void Csv_WrapsTextWithCommasInQuotes()
    {
        List<HoursSummaryRowViewModel> rows = new List<HoursSummaryRowViewModel>();
        rows.Add(MakeRow("Santos, Maria", "Acme Software"));

        string csv = HoursCsvWriter.BuildCsv(rows);

        Assert.Contains("\"Santos, Maria\",Acme Software", csv);
    }

    [Fact]
    public void Csv_DoublesQuotesInsideText()
    {
        List<HoursSummaryRowViewModel> rows = new List<HoursSummaryRowViewModel>();
        rows.Add(MakeRow("Maria Santos", "The \"Best\" Company"));

        string csv = HoursCsvWriter.BuildCsv(rows);

        Assert.Contains("\"The \"\"Best\"\" Company\"", csv);
    }

    [Fact]
    public void Csv_StopsFormulasFromRunningInExcel()
    {
        List<HoursSummaryRowViewModel> rows = new List<HoursSummaryRowViewModel>();
        rows.Add(MakeRow("=SUM(A1)", "Acme Software"));

        string csv = HoursCsvWriter.BuildCsv(rows);

        Assert.Contains("'=SUM(A1)", csv);
    }
}
