using Kitbash.Core.Platform;

namespace Kitbash.Tools;

/// <summary>Building a tool in a folder on this machine before it runs.</summary>
public interface IToolBuilder
{
    /// <summary>
    /// Runs the tool's build in its own folder and waits for it. Cancelling kills it and
    /// everything it started.
    /// </summary>
    /// <exception cref="ArgumentException">The tool names no build.</exception>
    /// <exception cref="ProcessStartException">The build could not be started.</exception>
    Task<ToolBuildOutcome> BuildAsync(InstalledTool tool, CancellationToken cancellation);
}
