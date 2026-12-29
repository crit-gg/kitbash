using System.Globalization;
using Kitbash.Core.IO;
using Kitbash.Core.Platform;

namespace Kitbash.Core.Godot;

internal sealed class CompilerServer : ICompilerServer
{
    /// <summary>The longest a finished build waits on this.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly IProcessRunner _processes;
    private readonly IExternalTools _tools;
    private readonly IFileSystem _fileSystem;
    private readonly TimeProvider _time;

    public CompilerServer(
        IProcessRunner processes, IExternalTools tools, IFileSystem fileSystem, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(processes);
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(time);

        _processes = processes;
        _tools = tools;
        _fileSystem = fileSystem;
        _time = time;
    }

    public async Task KeepWarmAsync(string directory, TimeSpan idle, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);

        if (_tools.Dotnet.Path is not { } dotnet)
        {
            return;
        }

        using var patience = new CancellationTokenSource(Patience, _time);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, patience.Token);

        try
        {
            if (await FindCompilerAsync(dotnet, directory, either.Token).ConfigureAwait(false) is not { } compiler)
            {
                return;
            }

            // Roslyn exits after ten idle minutes and MSBuild has no property for it. Any
            // request can ask for longer, and /version is one that compiles nothing.
            var seconds = ((int)idle.TotalSeconds).ToString(CultureInfo.InvariantCulture);

            await _processes.ReadAsync(
                ProcessRequest.CommandIn(
                    directory, dotnet, compiler, "/shared", $"/keepalive:{seconds}", "/version"),
                either.Token).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is ProcessStartException or OperationCanceledException)
        {
        }
    }

    /// <summary>
    /// The compiler in the SDK this folder builds with. Each SDK has a server of its own, and
    /// a global.json can pick an older one.
    /// </summary>
    private async Task<string?> FindCompilerAsync(
        string dotnet, string directory, CancellationToken cancellationToken)
    {
        var asked = await _processes.ReadAsync(
            ProcessRequest.CommandIn(directory, dotnet, "--version"), cancellationToken).ConfigureAwait(false);
        var version = asked.StandardOutput.Trim();

        if (!asked.Succeeded || version.Length == 0)
        {
            return null;
        }

        var listed = await _processes.ReadAsync(
            ProcessRequest.CommandIn(directory, dotnet, "--list-sdks"), cancellationToken).ConfigureAwait(false);

        // Each line is a version and the folder holding it, such as 10.0.116 [/usr/share/dotnet/sdk].
        var start = version + " [";
        var line = listed.Lines.FirstOrDefault(
            line => line.StartsWith(start, StringComparison.Ordinal) && line.EndsWith(']'));

        if (line is null)
        {
            return null;
        }

        var compiler = Path.Combine(line[start.Length..^1], version, "Roslyn", "bincore", "csc.dll");

        return _fileSystem.FileExists(compiler) ? compiler : null;
    }
}
