using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Kitbash.Tools;
using Kitbash.Ui.Controls;

namespace Kitbash.Views;

/// <summary>The splash a tool wears while it builds, carrying the tool's own mark and name.</summary>
public sealed class ToolBuildSplash : SplashWindow
{
    /// <summary>The square the letter is centred in, in the units the splash scales from.</summary>
    private const double LetterBox = 26;

    private const double LetterSize = 17;

    private readonly CancellationTokenSource _cancellation = new();
    private bool _closed;

    /// <param name="owner">Where the letter's font and colour are looked up.</param>
    /// <param name="icon">The tool's own art, or null to draw the first letter of its name.</param>
    public ToolBuildSplash(Window owner, InstalledTool tool, Bitmap? icon)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(tool);

        Mark = icon ?? Letter(owner, tool.Name);
        ShowMarkFrame = icon is null;
        AppName = tool.Name;
        AppVersion = tool.Version.ToString();
        Description = tool.Summary;

        Closed += (_, _) =>
        {
            _closed = true;
            _cancellation.Cancel();
        };
    }

    /// <summary>
    /// Shows the splash and builds the tool under it. Closing the splash cancels the build,
    /// which kills it and everything it started. Called once.
    /// </summary>
    /// <returns>How the build ended, or null when the person closed the splash.</returns>
    public async Task<ToolBuildOutcome?> RunAsync(Func<CancellationToken, Task<ToolBuildOutcome>> work)
    {
        ArgumentNullException.ThrowIfNull(work);

        Show();
        Report("Building");

        try
        {
            return await work(_cancellation.Token);
        }
        catch (OperationCanceledException) when (_cancellation.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            if (!_closed)
            {
                Close();
            }

            _cancellation.Dispose();
        }
    }

    /// <summary>
    /// The first letter of the name, the way a tool card draws one, as an image the splash
    /// can hold. The clear square keeps a narrow letter from being stretched to fill it.
    /// </summary>
    private static IImage Letter(Window owner, string name)
    {
        var letter = name.Length == 0 ? "?" : name[..1].ToUpperInvariant();
        var family = Find(owner, "FontFamilyUi", FontFamily.Default);
        var weight = Find(owner, "FontWeightStrong", FontWeight.Bold);
        var ink = Find<IBrush>(owner, "Accent", Brushes.White);

        var text = new FormattedText(
            letter,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(family, FontStyle.Normal, weight),
            LetterSize,
            ink);

        var origin = new Point((LetterBox - text.Width) / 2, (LetterBox - text.Height) / 2);

        var drawing = new DrawingGroup();

        drawing.Children.Add(new GeometryDrawing
        {
            Brush = Brushes.Transparent,
            Geometry = new RectangleGeometry(new Rect(0, 0, LetterBox, LetterBox)),
        });

        if (text.BuildGeometry(origin) is { } glyph)
        {
            drawing.Children.Add(new GeometryDrawing { Brush = ink, Geometry = glyph });
        }

        return new DrawingImage(drawing);
    }

    private static T Find<T>(Window owner, string key, T fallback) =>
        owner.TryFindResource(key, owner.ActualThemeVariant, out var value) && value is T found
            ? found
            : fallback;
}
