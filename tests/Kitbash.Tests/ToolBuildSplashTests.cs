using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Kitbash.Tools;
using Kitbash.Ui.Controls;
using Kitbash.Views;

namespace Kitbash.Tests;

/// <summary>The splash a tool builds under and the output a failed build leaves, drawn headlessly.</summary>
public sealed class ToolBuildSplashTests
{
    [AvaloniaFact]
    public async Task ABuildThatEndsClosesItsSplashAndSaysHowItEnded()
    {
        var owner = new Window();
        var splash = new ToolBuildSplash(owner, Tool(), icon: null);
        var built = new ToolBuildOutcome(0, ["done"]);

        var outcome = await splash.RunAsync(_ =>
        {
            Assert.True(splash.IsVisible);
            Assert.True(splash.IsProgressVisible);
            Assert.Equal("Building", splash.Status);

            return Task.FromResult(built);
        });

        Assert.Same(built, outcome);
        Assert.False(splash.IsVisible);
    }

    /// <summary>Closing the splash is how a person cancels, so the build sees its token go.</summary>
    [AvaloniaFact]
    public async Task ClosingTheSplashCancelsTheBuild()
    {
        var owner = new Window();
        var splash = new ToolBuildSplash(owner, Tool(), icon: null);

        var running = splash.RunAsync(async cancellation =>
        {
            await Task.Delay(Timeout.Infinite, cancellation);

            return new ToolBuildOutcome(0, []);
        });

        splash.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.Null(await running);
    }

    /// <summary>A tool with no art gets its letter on the accent tile, the way its card does.</summary>
    [AvaloniaFact]
    public void AToolWithNoArtWearsItsLetter()
    {
        var splash = new ToolBuildSplash(new Window(), Tool(), icon: null);

        Assert.IsType<DrawingImage>(splash.Mark);
        Assert.True(splash.ShowMarkFrame);
        Assert.Equal("Sprites", splash.AppName);
        Assert.Equal("1.0.0", splash.AppVersion);
    }

    [AvaloniaFact]
    public async Task AFailedBuildShowsWhatItWrote()
    {
        var owner = new Window();
        owner.Show();

        var showing = ToolRunDialog.ShowBuildOutputAsync(
            owner, Tool(), new ToolBuildOutcome(1, ["error CS1002: ; expected"]));

        Dispatcher.UIThread.RunJobs();

        var dialog = Assert.Single(owner.OwnedWindows.OfType<ToolRunDialog>());

        Assert.Equal("Sprites did not build", dialog.FindControl<TextBlock>("Stage")!.Text);
        Assert.Contains("code 1", dialog.FindControl<Alert>("Failure")!.Title ?? string.Empty, StringComparison.Ordinal);
        Assert.True(dialog.HasOutput);
        Assert.True(dialog.FindControl<Expander>("Log")!.IsExpanded);

        dialog.Close();
        await showing;
        owner.Close();
    }

    private static InstalledTool Tool() => FakeScriptTool.Built();
}
