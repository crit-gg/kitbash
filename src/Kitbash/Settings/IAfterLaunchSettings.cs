using Kitbash.Tools;

namespace Kitbash.Settings;

/// <summary>
/// What the launcher does with itself after it has started something. Read again at every
/// launch, so a change applies at once.
/// </summary>
public interface IAfterLaunchSettings
{
    /// <summary>Once a project manager is running.</summary>
    AfterLaunchAction AfterProjectManager { get; }

    /// <summary>Once a project is open in the editor.</summary>
    AfterLaunchAction AfterEditor { get; }

    /// <summary>Once a project is running.</summary>
    AfterLaunchAction AfterPlay { get; }

    /// <summary>Once a tool from the Open in menu is running.</summary>
    AfterLaunchAction AfterExternalTool { get; }

    /// <summary>Once a Kitbash tool is running, when neither the person nor the tool has said otherwise.</summary>
    AfterLaunchAction AfterTool { get; }

    /// <summary>The person's answer for this tool, then what the tool asks for, then <see cref="AfterTool"/>.</summary>
    /// <param name="asked">What the tool's manifest asks for, or null when it asks nothing.</param>
    AfterLaunchAction ForTool(ToolId id, AfterLaunchAction? asked = null);
}
