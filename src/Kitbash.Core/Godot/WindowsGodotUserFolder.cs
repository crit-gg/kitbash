namespace Kitbash.Core.Godot;

/// <summary>
/// Godot on Windows takes its data folder from <c>APPDATA</c>, which is
/// <c>OS_Windows::get_config_path</c> in the 4.7.1 source. Not run on Windows yet.
/// </summary>
internal sealed class WindowsGodotUserFolder : IGodotUserFolder
{
    private const string Variable = "APPDATA";

    public bool CanMove => true;

    public IReadOnlyDictionary<string, string> EnvironmentFor(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);

        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [Variable] = Path.GetFullPath(directory) };
    }
}
