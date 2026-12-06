using Kitbash.Core.Godot;
using Microsoft.Extensions.DependencyInjection;

namespace Kitbash.Core.Tests.Godot;

/// <summary>The one registered for the OS this runs on, and what it asks the game to read.</summary>
public sealed class GodotUserFolderTests
{
    private readonly IGodotUserFolder _folder = new ServiceCollection()
        .AddKitbashGodotProjects()
        .BuildServiceProvider()
        .GetRequiredService<IGodotUserFolder>();

    [Fact]
    public void LinuxMovesTheDataHome()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Only Linux reads XDG_DATA_HOME.");

        var directory = Path.Combine(Path.GetTempPath(), "instance");

        Assert.True(_folder.CanMove);
        Assert.Equal(directory, _folder.EnvironmentFor(directory)["XDG_DATA_HOME"]);
    }

    [Fact]
    public void WindowsMovesAppData()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows reads APPDATA.");

        var directory = Path.Combine(Path.GetTempPath(), "instance");

        Assert.True(_folder.CanMove);
        Assert.Equal(directory, _folder.EnvironmentFor(directory)["APPDATA"]);
    }

    [Fact]
    public void MacOSMovesNothing()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "Only macOS leaves the folder alone.");

        Assert.False(_folder.CanMove);
        Assert.Empty(_folder.EnvironmentFor(Path.GetTempPath()));
    }
}
