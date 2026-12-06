using Kitbash.Core.Platform;
using Kitbash.Tools;

namespace Kitbash.Tests;

/// <summary>A real build script run by the real builder, in a temporary folder.</summary>
public sealed class ToolBuilderTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("kitbash-build-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>Output and error are both kept, and the build runs in the tool's folder.</summary>
    [Fact]
    public async Task ABuildKeepsWhatItWroteAndHowItEnded()
    {
        var tool = Tool(
            """
            echo "building in $(pwd)"
            echo "warning: careful" >&2
            exit 4
            """);

        var outcome = await Builder().BuildAsync(tool, TestContext.Current.CancellationToken);

        Assert.Equal(4, outcome.ExitCode);
        Assert.False(outcome.Worked);
        Assert.Equal([$"building in {Path.GetFullPath(_root)}", "warning: careful"], outcome.Output);
    }

    [Fact]
    public async Task ABuildThatWorkedSaysSo()
    {
        var outcome = await Builder().BuildAsync(Tool("true"), TestContext.Current.CancellationToken);

        Assert.True(outcome.Worked);
    }

    /// <summary>Closing the splash cancels, and that has to stop the build rather than wait it out.</summary>
    [Fact]
    public async Task CancellingStopsTheBuild()
    {
        var tool = Tool("sleep 30");

        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        var started = DateTime.UtcNow;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Builder().BuildAsync(tool, cancellation.Token));

        Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task AToolNamingNoBuildIsRefused()
    {
        var tool = FakeScriptTool.Built(_root, "run.sh");

        await Assert.ThrowsAsync<ArgumentException>(
            () => Builder().BuildAsync(tool, TestContext.Current.CancellationToken));
    }

    private static IToolBuilder Builder() => new ToolBuilder(new ProcessRunner(new NoBundle()));

    private InstalledTool Tool(string body)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "A shell script does not run on Windows.");

        var file = Path.Combine(_root, "build.sh");

        File.WriteAllText(file, $"#!/bin/sh\n{body}\n");

        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        return FakeScriptTool.Built(_root, "run.sh") with { Build = new ToolCommand(file, []) };
    }

    private sealed class NoBundle : IBundleEnvironment
    {
        public IReadOnlyDictionary<string, string> Outside { get; } =
            new Dictionary<string, string>(StringComparer.Ordinal);
    }
}
