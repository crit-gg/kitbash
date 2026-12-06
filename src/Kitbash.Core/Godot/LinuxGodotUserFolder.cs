namespace Kitbash.Core.Godot;

/// <summary>
/// Godot on Linux takes its data folder from <c>XDG_DATA_HOME</c> when that is an absolute
/// path, which is <c>OS_LinuxBSD::get_data_path</c> in the 4.7.1 source.
/// </summary>
internal sealed class LinuxGodotUserFolder : IGodotUserFolder
{
    private const string Variable = "XDG_DATA_HOME";

    public bool CanMove => true;

    public IReadOnlyDictionary<string, string> EnvironmentFor(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);

        return new Dictionary<string, string>(StringComparer.Ordinal) { [Variable] = Path.GetFullPath(directory) };
    }
}
