using System.Security.Cryptography;

namespace OjtMonitoringSystem.Services;

/// <summary>
/// Generates a random initial password that satisfies the default ASP.NET Core Identity rules
/// (at least 6 characters, with an uppercase letter, a lowercase letter, a digit and a symbol).
/// Look-alike characters (0/O, 1/l/I) are left out so it is easy to read out or type.
/// </summary>
public static class PasswordGenerator
{
    private const string Upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Lower = "abcdefghijkmnopqrstuvwxyz";
    private const string Digits = "23456789";
    private const string Symbols = "@#$%&*!?";

    public static string Generate(int length = 12)
    {
        if (length < 8) length = 8;

        var chars = new List<char>
        {
            Pick(Upper), Pick(Lower), Pick(Digits), Pick(Symbols)
        };

        var all = Upper + Lower + Digits + Symbols;
        while (chars.Count < length) chars.Add(Pick(all));

        // Fisher-Yates shuffle so the guaranteed characters are not always first.
        for (var i = chars.Count - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars.ToArray());
    }

    private static char Pick(string set) => set[RandomNumberGenerator.GetInt32(set.Length)];
}
