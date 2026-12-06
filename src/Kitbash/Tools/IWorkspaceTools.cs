using Kitbash.Core.Workspaces;

namespace Kitbash.Tools;

/// <summary>
/// The tools a workspace carries in its own <c>.kitbash/tools</c>, one folder each. They
/// are installed wherever the workspace is, so nothing installs or removes them.
/// </summary>
public interface IWorkspaceTools
{
    /// <summary>
    /// Every folder there that holds a tool this machine can run, by name. Touches a disk,
    /// so call it off the UI thread. A folder it cannot make sense of is logged and left out.
    /// </summary>
    IReadOnlyList<InstalledTool> Read(Workspace workspace);
}
