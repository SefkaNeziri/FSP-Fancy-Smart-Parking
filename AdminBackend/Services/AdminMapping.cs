using System.Globalization;

namespace AdminBackend.Services;

/// <summary>Conversions between the database values and the values the admin website shows.</summary>
public static class AdminMapping
{
    // Database spot_status <-> labels used in the admin website.
    private static readonly Dictionary<string, string> SpotStatusLabels = new()
    {
        ["AVAILABLE"] = "Available",
        ["RESERVED"] = "Booked",
        ["OCCUPIED"] = "In Use",
        ["OUT_OF_SERVICE"] = "Unavailable"
    };

    public static string SpotStatusLabel(string databaseValue) =>
        SpotStatusLabels.TryGetValue(databaseValue, out string? label) ? label : databaseValue;

    public static string SpotStatusValue(string label)
    {
        foreach ((string value, string text) in SpotStatusLabels)
        {
            if (string.Equals(text, label, StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, label, StringComparison.OrdinalIgnoreCase))
            {
                return value;
            }
        }
        throw new ArgumentException($"Unknown spot status '{label}'");
    }

    /// <summary>"DRIVER" -> "Driver"</summary>
    public static string RoleLabel(string role) =>
        string.IsNullOrEmpty(role) ? role : role[..1].ToUpperInvariant() + role[1..].ToLowerInvariant();

    public static decimal Money(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    public static string Money(decimal value) => value.ToString(CultureInfo.InvariantCulture);
}
