using System.Text.RegularExpressions;
using PAYROLLSystemApp.Services;

namespace PayrollChecks;

/// <summary>
/// The manual that Help &amp; Updates opens: the copy shipped beside the app
/// (manual.md) turns into a page whose every in-page link lands on a heading.
/// </summary>
internal static class ManualChecks
{
    public static void Run(string appBin)
    {
        Check.Section("The user manual (Help & Updates)");

        var path = Path.Combine(appBin, UserManual.AssetName);
        Check.That("manual.md ships beside the app", File.Exists(path), path);
        if (!File.Exists(path))
            return;

        var html = UserManual.ToHtml(File.ReadAllText(path), "9.9");

        Check.That("the page names the version", html.Contains("Manual for version 9.9"));
        Check.That("tables are rendered as tables", html.Contains("<table>"));
        Check.That("no Markdown table syntax is left over", !html.Contains("|---|"));

        var ids = Regex.Matches(html, "id=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToHashSet();
        var links = Regex.Matches(html, "href=\"#([^\"]+)\"").Select(m => m.Groups[1].Value).Distinct().ToList();
        var broken = links.Where(l => !ids.Contains(l)).ToList();

        Check.That($"all {links.Count} in-page links land on a heading", links.Count > 0 && broken.Count == 0,
            string.Join(", ", broken));
    }
}
