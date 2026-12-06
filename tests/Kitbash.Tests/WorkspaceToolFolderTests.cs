using Kitbash.Core.IO;
using Kitbash.Core.Settings;
using Kitbash.Core.Workspaces;
using Kitbash.Tools;

namespace Kitbash.Tests;

/// <summary>
/// What a workspace carries in its own <c>.kitbash/tools</c>. Real folders in a temporary
/// directory, since which folders and files are there is the whole of what is decided.
/// </summary>
public sealed class WorkspaceToolFolderTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("kitbash-carried-").FullName;

    private readonly WorkspaceTools _tools;

    public WorkspaceToolFolderTests()
    {
        var files = new FileSystem();

        _tools = new WorkspaceTools(
            files,
            new ToolFolderReader(new ToolManifestReader(files), new ToolRuntime(), files),
            new ToolLog());
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>Each of the three forms Install from folder reads, under the workspace source.</summary>
    [Fact]
    public void EveryFolderFormIsATool()
    {
        Write("export", ToolManifestReader.DevelopmentFileName, """{ "command": ["python3", "export.py"] }""");
        Write("foundry", ToolManifestReader.FileName, Manifest);
        Write("sprites", "Sprites.csproj", string.Empty);

        var tools = _tools.Read(Workspace());

        Assert.Equal(
            ["workspace.export", "workspace.foundry", "workspace.sprites"],
            tools.Select(tool => tool.Id.Value));

        Assert.All(tools, tool => Assert.True(tool.IsLinked));
        Assert.Equal(Path.Combine(Tools, "export"), tools[0].Directory);
    }

    [Fact]
    public void AWorkspaceWithNoToolsFolderCarriesNothing()
    {
        Assert.Empty(_tools.Read(Workspace()));
    }

    [Fact]
    public void AWorkspaceThatHasGoneCarriesNothing()
    {
        Write("export", ToolManifestReader.DevelopmentFileName, """{ "command": ["python3"] }""");

        Assert.Empty(_tools.Read(Workspace() with { Exists = false }));
    }

    /// <summary>A folder that is not a tool is left out and its neighbour is still read.</summary>
    [Fact]
    public void ABrokenFolderLeavesItsNeighbourAlone()
    {
        Write("broken", "notes.txt", "nothing here");
        Write("export", ToolManifestReader.DevelopmentFileName, """{ "command": ["python3"] }""");

        Assert.Equal("workspace.export", Assert.Single(_tools.Read(Workspace())).Id.Value);
    }

    /// <summary>Two folders claiming one id keep the first in ordinal folder order.</summary>
    [Fact]
    public void ASharedIdKeepsTheFirstFolder()
    {
        Write("a", ToolManifestReader.DevelopmentFileName, """{ "id": "export", "command": ["one"] }""");
        Write("b", ToolManifestReader.DevelopmentFileName, """{ "id": "export", "command": ["two"] }""");

        Assert.Equal("one", Assert.Single(_tools.Read(Workspace())).Executable);
    }

    [Fact]
    public void AFileInTheToolsFolderIsNotATool()
    {
        Directory.CreateDirectory(Tools);
        File.WriteAllText(Path.Combine(Tools, "README.md"), "Team tools.");

        Assert.Empty(_tools.Read(Workspace()));
    }

    private const string Manifest =
        """
        {
          "manifest": 1,
          "id": "foundry",
          "name": "Foundry",
          "version": "1.0.0",
          "payloads": [ { "runtime": "any", "executable": "run.sh" } ]
        }
        """;

    private string Tools => new WorkspacePaths(_root).ToolsDirectory;

    private Workspace Workspace() => new(_root, "Art", Exists: true, HasRepository: false);

    private void Write(string folder, string name, string contents)
    {
        var directory = Path.Combine(Tools, folder);

        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, name), contents);
    }
}
