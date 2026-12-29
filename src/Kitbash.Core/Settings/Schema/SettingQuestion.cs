namespace Kitbash.Core.Settings.Schema;

/// <summary>What a settings window asks before a toggle is turned on.</summary>
/// <param name="Accept">The button that turns it on. The other one is always Cancel.</param>
public sealed record SettingQuestion(string Title, string Heading, string Detail, string Accept);
