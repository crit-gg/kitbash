namespace Kitbash.Core.Godot;

/// <summary>
/// Godot on macOS builds its data folder from <c>HOME</c> alone, and moving that moves
/// everything else the process reads from home, so the folder is left where it is.
/// </summary>
internal sealed class MacGodotUserFolder : IGodotUserFolder
{
    public bool CanMove => false;

    public IReadOnlyDictionary<string, string> EnvironmentFor(string directory) =>
        new Dictionary<string, string>(StringComparer.Ordinal);
}
