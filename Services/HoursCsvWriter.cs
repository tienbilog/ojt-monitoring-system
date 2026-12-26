using System.Globalization;
using System.Text;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Services;

public static class HoursCsvWriter
{
    public static string BuildCsv(List<HoursSummaryRowViewModel> rows)
    {
        StringBuilder csv = new StringBuilder();

        // First line: the column names
        csv.AppendLine("Student,Company,Required hours,Approved hours,Remaining hours");

        // One line per row
        foreach (HoursSummaryRowViewModel row in rows)
        {
            string line = CleanText(row.StudentName) + ","
                        + CleanText(row.CompanyName) + ","
                        + FormatHours(row.RequiredHours) + ","
                        + FormatHours(row.ApprovedHours) + ","
                        + FormatHours(row.RemainingHours);

            csv.AppendLine(line);
        }

        return csv.ToString();
    }
    private static string FormatHours(decimal hours)
    {
        return hours.ToString("0.0", CultureInfo.InvariantCulture);
    }
    private static string CleanText(string? text)
    {
        if (text == null)
        {
            return "";
        }

        if (text.StartsWith("=") || text.StartsWith("+") || text.StartsWith("-") || text.StartsWith("@"))
        {
            text = "'" + text;
        }

        if (text.Contains(",") || text.Contains("\"") || text.Contains("\n") || text.Contains("\r"))
        {
            text = "\"" + text.Replace("\"", "\"\"") + "\"";
        }

        return text;
    }
}
