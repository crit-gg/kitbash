namespace Kitbash.Tools;

/// <summary>How a tool's build ended, and everything it wrote on the way.</summary>
/// <param name="ExitCode">Zero when the build says it worked.</param>
/// <param name="Output">What it wrote to output and then to error, a line each.</param>
public sealed record ToolBuildOutcome(int ExitCode, IReadOnlyList<string> Output)
{
    public bool Worked => ExitCode == 0;
}
