using System.Text;
using Kitbash.Core.Platform;

namespace Kitbash.Tools;

/// <summary>Runs the build a tool's folder names and keeps what it wrote.</summary>
public sealed class ToolBuilder : IToolBuilder
{
    private readonly IProcessRunner _processes;

    public ToolBuilder(IProcessRunner processes)
    {
        ArgumentNullException.ThrowIfNull(processes);
        _processes = processes;
    }

    public async Task<ToolBuildOutcome> BuildAsync(InstalledTool tool, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(tool);

        if (tool.Build is not { } build)
        {
            throw new ArgumentException($"{tool.Name} names no build.", nameof(tool));
        }

        var request = new ProcessRequest(build.Program, build.Arguments, UseShellExecute: false, tool.Directory)
        {
            TextEncoding = Encoding.UTF8,
        };

        var output = await _processes.ReadAsync(request, cancellation).ConfigureAwait(false);

        return new ToolBuildOutcome(output.ExitCode, [.. Lines(output.StandardOutput), .. Lines(output.StandardError)]);
    }

    private static IEnumerable<string> Lines(string text) =>
        text.Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.Length > 0);
}
