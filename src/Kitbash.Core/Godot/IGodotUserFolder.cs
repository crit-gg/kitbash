namespace Kitbash.Core.Godot;

/// <summary>
/// Moves where a running Godot game keeps <c>user://</c>, so two copies of one game do not
/// share settings and saves. Godot reads the folder from the environment on some platforms.
/// </summary>
public interface IGodotUserFolder
{
    /// <summary>False where the platform gives no way to move it for one process.</summary>
    bool CanMove { get; }

    /// <summary>
    /// What to add to the game's environment so its data folder is <paramref name="directory"/>,
    /// or empty where <see cref="CanMove"/> is false. The game's own folder goes inside it.
    /// </summary>
    IReadOnlyDictionary<string, string> EnvironmentFor(string directory);
}
