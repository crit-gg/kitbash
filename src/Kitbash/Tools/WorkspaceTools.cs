using Kitbash.Core.IO;
using Kitbash.Core.Settings;
using Kitbash.Core.Workspaces;

namespace Kitbash.Tools;

/// <summary>
/// Reads each folder under a workspace's <c>.kitbash/tools</c> the way Install from folder
/// reads one, under the workspace source. Nothing in the folders is written to.
/// </summary>
public sealed class WorkspaceTools : IWorkspaceTools
{
    private readonly IFileSystem _files;
    private readonly IToolFolderReader _folders;
    private readonly ToolLog _log;

    public WorkspaceTools(IFileSystem files, IToolFolderReader folders, ToolLog log)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(folders);
        ArgumentNullException.ThrowIfNull(log);

        _files = files;
        _folders = folders;
        _log = log;
    }

    public IReadOnlyList<InstalledTool> Read(Workspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);

        if (!workspace.Exists)
        {
            return [];
        }

        List<InstalledTool> found = [];
        HashSet<ToolId> held = [];

        // Ordinal folder order, so the folder that keeps a shared id is the same every time.
        foreach (var folder in _files.EnumerateDirectories(new WorkspacePaths(workspace.Root).ToolsDirectory))
        {
            if (Describe(folder) is not { } tool)
            {
                continue;
            }

            if (!held.Add(tool.Id))
            {
                _log.Say($"'{folder}' is also {tool.Id}, so it is left out");
                continue;
            }

            found.Add(tool);
        }

        return [.. found.OrderBy(tool => tool.Name, StringComparer.CurrentCulture)];
    }

    private InstalledTool? Describe(string folder)
    {
        try
        {
            return _folders.Read(folder, ToolId.WorkspaceSource);
        }
        catch (Exception exception) when (exception is ToolManifestException or IOException
            or UnauthorizedAccessException)
        {
            _log.Say($"'{folder}' holds no tool this machine can run.", exception);
            return null;
        }
    }
}
