using System.Net;
using System.Text;
using Markdig;

namespace PAYROLLSystemApp.Services;

/// <summary>
/// The staff manual, opened from Help &amp; Updates.
///
/// <para>The manual is written in Markdown (<c>Resources/Styles/tutorial.md</c>)
/// and ships inside the app as <c>manual.md</c>, so every installed version
/// carries the manual for that version. Clicking the button turns it into one
/// self-contained web page in <c>Documents\Payroll MS\Manual</c> and opens it in
/// the browser, where it can be searched with Ctrl+F and printed. The page is
/// rewritten on every click, so it is never older than the app.</para>
/// </summary>
public static class UserManual
{
    /// <summary>The manual's name inside the app package (see the .csproj).</summary>
    public const string AssetName = "manual.md";

    public const string FileName = "Payroll MS user manual.html";

    public static string Folder => AppPaths.DocumentsFolder("Manual");

    /// <summary>Writes the page for the running version and returns its path.</summary>
    public static async Task<string> WriteAsync()
    {
        string markdown;

        await using (var stream = await FileSystem.OpenAppPackageFileAsync(AssetName).ConfigureAwait(false))
        using (var reader = new StreamReader(stream, Encoding.UTF8))
        {
            markdown = await reader.ReadToEndAsync().ConfigureAwait(false);
        }

        Directory.CreateDirectory(Folder);
        var path = Path.Combine(Folder, FileName);

        await File.WriteAllTextAsync(path, ToHtml(markdown, AppVersion.Display), new UTF8Encoding(true))
            .ConfigureAwait(false);

        return path;
    }

    // GitHub-style identifiers first, so headings keep their leading number
    // ("4-the-cut-off-workflow-…") and the manual's Contents links resolve.
    // Added before the advanced extensions, whose own default would drop it.
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAutoIdentifiers(Markdig.Extensions.AutoIdentifiers.AutoIdentifierOptions.GitHub)
        .UseAdvancedExtensions()
        .Build();

    /// <summary>The whole page: the manual's HTML inside a plain, printable layout.</summary>
    internal static string ToHtml(string markdown, string version)
    {
        var body = Markdown.ToHtml(markdown, Pipeline);
        var title = WebUtility.HtmlEncode($"Payroll Management System — User manual (version {version})");

        return $$"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{{title}}</title>
            <style>
              :root { color-scheme: light; }
              body { font: 15px/1.55 "Segoe UI", system-ui, sans-serif; color: #1f2330; background: #fff;
                     max-width: 980px; margin: 0 auto; padding: 24px 32px 64px; }
              .version { color: #6b7085; font-size: 13px; margin-bottom: 8px; }
              h1 { font-size: 26px; margin: 8px 0 12px; }
              h2 { font-size: 21px; margin-top: 36px; padding-bottom: 4px; border-bottom: 2px solid #4338ca; }
              h3 { font-size: 17px; margin-top: 26px; }
              h4 { font-size: 15px; margin-top: 20px; }
              a { color: #4338ca; }
              code { font-family: Consolas, monospace; font-size: 13px; background: #f1f2f6; padding: 1px 4px; border-radius: 3px; }
              pre { background: #f6f7fa; border: 1px solid #e1e3ea; border-radius: 6px; padding: 12px; overflow-x: auto; line-height: 1.35; }
              pre code { background: none; padding: 0; }
              table { border-collapse: collapse; margin: 12px 0; width: 100%; }
              th, td { border: 1px solid #d9dce5; padding: 6px 9px; text-align: left; vertical-align: top; }
              th { background: #eef0f7; }
              tr:nth-child(even) td { background: #fafbfd; }
              blockquote { margin: 12px 0; padding: 8px 14px; border-left: 4px solid #4338ca; background: #f3f2fd; }
              blockquote p { margin: 4px 0; }
              hr { border: none; border-top: 1px solid #e1e3ea; margin: 28px 0; }
              @media print {
                body { max-width: none; padding: 0; font-size: 11pt; }
                h2 { page-break-before: always; }
                h2:first-of-type { page-break-before: avoid; }
                table, pre, blockquote { page-break-inside: avoid; }
                a { color: inherit; text-decoration: none; }
              }
            </style>
            </head>
            <body>
            <div class="version">Manual for version {{WebUtility.HtmlEncode(version)}} · Ctrl+F to search · Ctrl+P to print</div>
            {{body}}
            </body>
            </html>
            """;
    }
}
