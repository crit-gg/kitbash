using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Kitbash.Core;
using Kitbash.Core.IO;
using Kitbash.Core.Settings;
using Kitbash.Core.Settings.Schema;
using Kitbash.Ui.Controls;
using Kitbash.Ui.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Kitbash.Tests;

/// <summary>
/// The question a toggle asks before it is turned on, over the real Godot engines page in
/// the real settings window.
/// </summary>
public sealed class SettingQuestionTests : IDisposable
{
    private const string Key = "godot.keepCompilerWarm";

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"kitbash-question-{Guid.NewGuid():N}");
    private readonly ServiceProvider _services;

    public SettingQuestionTests()
    {
        _services = new ServiceCollection()
            .AddSingleton<IUserDirectories>(new FakeUserDirectories(_root))
            .AddKitbashSettingsSchema()
            .AddSingleton<IApplicationRestart>(new FakeRestart())
            .BuildServiceProvider();
    }

    public void Dispose()
    {
        _services.Dispose();

        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [AvaloniaFact]
    public async Task AcceptingStagesTheChange()
    {
        var (window, model) = await Shown();
        var toggle = Toggle(window);

        toggle.IsChecked = true;
        var question = Question(window);

        Assert.False(model.IsDirty);
        Assert.Equal("Keep the compiler running after a build?", question.GetControl<TextBlock>("Heading").Text);
        Draw(question, "question.png");

        await Press(question, "Accept");

        Assert.True(toggle.IsChecked);
        Assert.Equal(1, model.DirtyCount);

        // Off is the way out, so it goes straight back with nothing asked.
        toggle.IsChecked = false;
        await Settle();

        Assert.Empty(window.OwnedWindows);
        Assert.False(model.IsDirty);

        window.Close();
    }

    [AvaloniaFact]
    public async Task RefusingPutsTheToggleBack()
    {
        var (window, model) = await Shown();
        var toggle = Toggle(window);

        toggle.IsChecked = true;
        await Press(Question(window), "Refuse");

        Assert.False(toggle.IsChecked);
        Assert.False(model.IsDirty);

        // It asks again the next time rather than remembering the refusal.
        toggle.IsChecked = true;
        Question(window).Close();
        await Settle();

        Assert.False(toggle.IsChecked);
        Assert.False(model.IsDirty);

        window.Close();
    }

    [AvaloniaFact]
    public async Task AValueAlreadyOnIsReadWithoutAsking()
    {
        Directory.CreateDirectory(Path.Combine(_root, "config"));
        File.WriteAllText(Path.Combine(_root, "config", "kitbash.toml"), "[godot]\nkeepCompilerWarm = true\n");

        var (window, model) = await Shown();

        Assert.True(Toggle(window).IsChecked);
        Assert.Empty(window.OwnedWindows);
        Assert.False(model.IsDirty);

        window.Close();
    }

    private static ConfirmDialog Question(Window window)
    {
        Dispatcher.UIThread.RunJobs();

        return Assert.IsType<ConfirmDialog>(Assert.Single(window.OwnedWindows));
    }

    private static async Task Press(ConfirmDialog question, string button)
    {
        question.GetControl<Button>(button).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Settle();
    }

    /// <summary>A closed dialog brings the window forward, which reads the page off the UI thread.</summary>
    private static async Task Settle()
    {
        for (var pass = 0; pass < 10; pass++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }
    }

    private static void Draw(Window window, string name)
    {
        if (Environment.GetEnvironmentVariable("KITBASH_FRAMES") is { Length: > 0 } folder)
        {
            window.CaptureRenderedFrame()?.Save(Path.Combine(folder, name), new PngBitmapEncoderOptions());
        }
    }

    private static ToggleSwitch Toggle(Window window) =>
        window.GetVisualDescendants()
            .OfType<ToggleSwitch>()
            .Single(toggle => toggle.DataContext is SettingValueRowViewModel { Key: Key });

    private async Task<(SettingsWindow Window, SettingsWindowViewModel Model)> Shown()
    {
        var page = _services.GetRequiredService<GodotSettingsSchema>().Page;
        var model = new SettingsWindowViewModel(
            new SettingsSchema(SettingsScope.Global, "Kitbash Settings", [page]),
            _services.GetRequiredService<ISettingsInspector>(),
            _services.GetRequiredService<ISettingsWriter>(),
            _services.GetRequiredService<ISettingsValueConverter>(),
            _services.GetRequiredService<IPathShortener>(),
            _services.GetRequiredService<IApplicationRestart>());

        await model.OpenAsync(model.First());

        var window = new SettingsWindow { DataContext = model, Width = 900, Height = 700 };

        window.Show();
        await Settle();
        Draw(window, "page.png");

        return (window, model);
    }

    private sealed class FakeRestart : IApplicationRestart
    {
        public bool Restart() => throw new NotSupportedException();
    }

    private sealed class FakeUserDirectories(string root) : IUserDirectories
    {
        public string ConfigurationFor(string application) => Path.Combine(root, "config");

        public string StateFor(string application) => Path.Combine(root, "state");

        public string CacheFor(string application) => Path.Combine(root, "cache");

        public string RuntimeFor(string application) => Path.Combine(root, "runtime");
    }
}
