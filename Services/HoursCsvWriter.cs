using System.Globalization;
using System.Text;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Services;

// Turns the monitoring rows into CSV text (MS-011).
// Columns: student, company, required, approved, remaining hours.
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

    // Always use "." for decimals, whatever the computer's language setting is.
    private static string FormatHours(decimal hours)
    {
        return hours.ToString("0.0", CultureInfo.InvariantCulture);
    }

    // Makes text safe to put in one CSV cell.
    private static string CleanText(string? text)
    {
        if (text == null)
        {
            return "";
        }

        // Excel treats cells starting with = + - @ as formulas.
        // A leading ' stops that.
        if (text.StartsWith("=") || text.StartsWith("+") || text.StartsWith("-") || text.StartsWith("@"))
        {
            text = "'" + text;
        }

        // If the text has a comma, a quote or a line break, wrap it in quotes.
        // Quotes inside the text are doubled.
        if (text.Contains(",") || text.Contains("\"") || text.Contains("\n") || text.Contains("\r"))
        {
            text = "\"" + text.Replace("\"", "\"\"") + "\"";
        }

        return text;
    }
}
