using Kitbash.Core.Settings.Schema;

namespace Kitbash.Core.Settings;

internal sealed class GodotSettings : IGodotSettings
{
    private readonly GodotSettingsSchema _schema;
    private readonly IApplicationSettings _settings;

    public GodotSettings(GodotSettingsSchema schema, IApplicationSettings settings)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(settings);

        _schema = schema;
        _settings = settings;
    }

    public string EngineDirectory
    {
        get
        {
            var stored = _schema.EngineDirectory.Read(_settings.Global);

            // The rule refuses blank, but a hand edited file can still hold one, so it
            // falls back to the default.
            return string.IsNullOrWhiteSpace(stored) ? _schema.EngineDirectory.Default : stored;
        }
    }

    public Kitbash.Core.Godot.EngineId? DefaultEngine
    {
        get
        {
            var stored = _schema.DefaultEngine.Read(_settings.Global);

            return Kitbash.Core.Godot.EngineId.TryParse(stored, out var id) ? id : null;
        }
    }

    public void SetDefaultEngine(Kitbash.Core.Godot.EngineId? value) =>
        _settings.Set(SettingsScope.Global, _schema.DefaultEngine.Key, value?.ToString() ?? string.Empty);

    public bool DefaultOnPath => _schema.OnPath.Read(_settings.Global);

    public Kitbash.Core.Godot.GodotBuildTool BuildTool =>
        _schema.BuildTool.Read(_settings.Global) switch
        {
            "dotnet" => Kitbash.Core.Godot.GodotBuildTool.Dotnet,
            "editor" => Kitbash.Core.Godot.GodotBuildTool.Editor,
            "off" => Kitbash.Core.Godot.GodotBuildTool.None,

            // The rule refuses anything else, so this is the default arriving as itself.
            _ => Kitbash.Core.Godot.GodotBuildTool.Auto,
        };

    public bool KeepCompilerWarm => _schema.KeepCompilerWarm.Read(_settings.Global);

    public TimeSpan CompilerIdleTime
    {
        get
        {
            var setting = _schema.CompilerIdleMinutes;
            var stored = setting.Read(_settings.Global);

            // A hand edited file can hold a time outside the choices, and a read checks no rules.
            return TimeSpan.FromMinutes(
                setting.Rules.All(rule => rule.Allows(stored, out _)) ? stored : setting.Default);
        }
    }

    public void SetEngineDirectory(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        _settings.Set(SettingsScope.Global, _schema.EngineDirectory.Key, value);
    }
}
