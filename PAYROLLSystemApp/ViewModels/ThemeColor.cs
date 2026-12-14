namespace PAYROLLSystemApp.ViewModels;

/// <summary>
/// Status colours chosen in code (a run's status, a leave balance, a backup
/// that cannot be read) for use as <b>text</b>.
///
/// <para>The light-theme colours are too dark to read on the dark surfaces
/// (2.2–3.4:1 against the 4.5:1 small text needs), so in dark mode each is
/// swapped for the matching <c>…TextDark</c> colour in Theme.xaml. The colour
/// is picked when the row is built, so after switching theme the rows on screen
/// keep their old colours until the list is next loaded.</para>
/// </summary>
public static class ThemeColor
{
    private static readonly Dictionary<string, string> DarkText = new(StringComparer.OrdinalIgnoreCase)
    {
        ["#15803D"] = "#4ADE80", // Success  → SuccessTextDark
        ["#B45309"] = "#F5C77E", // Warning  → WarningTextDark
        ["#B91C1C"] = "#F87171", // Danger   → DangerTextDark
        ["#4338CA"] = "#A5A0FF", // Brand    → BrandTextDark
        ["#6B7085"] = "#9599AC", // MutedLight → MutedDark
        ["#9AA0B2"] = "#6E7285"  // FaintLight → FaintDark
    };

    /// <summary>The colour for text, given its light-theme hex value.</summary>
    public static Color Text(string lightHex) =>
        Color.FromArgb(IsDark && DarkText.TryGetValue(lightHex, out var dark) ? dark : lightHex);

    private static bool IsDark => Application.Current?.RequestedTheme == AppTheme.Dark;
}
