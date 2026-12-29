using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Kitbash.Core.Git;
using Kitbash.Core.Godot;
using Kitbash.Core.IO;
using Kitbash.Core.Platform;
using Kitbash.Core.Platform.Linux;
using Kitbash.Core.Platform.MacOS;
using Kitbash.Core.Platform.Openers;
using Kitbash.Core.Platform.Windows;
using Kitbash.Core.Projects;
using Kitbash.Core.Settings;
using Kitbash.Core.Settings.Schema;
using Kitbash.Core.Workspaces;

namespace Kitbash.Core;

/// <summary>
/// Service registration for Core. Each executable calls the pieces it needs and builds
/// its own provider. Static because the language requires a container for extension
/// methods.
/// </summary>
public static class KitbashCoreServices
{
    /// <summary>Said by every factory here, so they cannot drift apart.</summary>
    private const string Unsupported =
        "Kitbash supports Windows and Linux on x64 and macOS on Apple silicon.";

    /// <summary>Filesystem and environment access. Everything else builds on these.</summary>
    public static IServiceCollection AddKitbashIO(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<IFileSystem, FileSystem>();
        services.TryAddSingleton<IEnvironment, SystemEnvironment>();
        services.AddPlatformIO();

        return services;
    }

    /// <summary>
    /// The IO services that differ per OS. One test, so a new one of these never adds
    /// another place where the running OS is asked about.
    /// </summary>
    private static IServiceCollection AddPlatformIO(this IServiceCollection services)
    {
        if (OperatingSystem.IsWindows())
        {
            services.TryAddSingleton<IUserDirectories, WindowsUserDirectories>();
            services.TryAddSingleton<IPathShortener, WindowsPathShortener>();
            services.TryAddSingleton<IPathRules, WindowsPathRules>();

            // Setup.exe writes the shortcut and the uninstall entry, and there is no
            // bundle to correct for, so the integration is the url scheme alone.
            services.TryAddSingleton<IBundleEnvironment, PlainEnvironment>();
            services.TryAddSingleton<IDesktopIntegration, WindowsDesktopIntegration>();

            // No portal here, so picking a colour off the screen would mean a window over a
            // capture of the desktop, which is not built.
            services.TryAddSingleton<IScreenColour, NoScreenColour>();

            services.TryAddSingleton(new WindowChromeRule(WindowChromeKind.Drawn));

            // Snapping here measures the window rectangle and nothing describes a shadow to
            // it, so a drawn frame would have to give up its gutter rather than declare one.
            services.TryAddSingleton<IWindowShadow, NoWindowShadow>();

            return services;
        }

        if (OperatingSystem.IsLinux())
        {
            services.TryAddSingleton<IUserDirectories, LinuxUserDirectories>();
            services.TryAddSingleton<IPathShortener, UnixPathShortener>();
            services.TryAddSingleton<IPathRules, LinuxPathRules>();
            services.TryAddSingleton<IBundleEnvironment, AppImageEnvironment>();
            services.TryAddSingleton<IDesktopIntegration, LinuxDesktopIntegration>();
#if KITBASH_LINUX_SECRETS
            services.TryAddSingleton<IScreenColour, LinuxScreenColour>();
#else
            services.TryAddSingleton<IScreenColour, NoScreenColour>();
#endif

            services.TryAddSingleton(new WindowChromeRule(WindowChromeKind.Drawn));
            services.TryAddSingleton<IWindowShadow, X11WindowShadow>();

            return services;
        }

        if (OperatingSystem.IsMacOS())
        {
            services.TryAddSingleton<IUserDirectories, MacUserDirectories>();
            services.TryAddSingleton<IPathShortener, UnixPathShortener>();
            services.TryAddSingleton<IPathRules, MacPathRules>();

            // The bundle prepends nothing, an app in Applications is already in Launchpad
            // and Spotlight, and Info.plist declares the url scheme, so neither of these
            // has anything to do.
            services.TryAddSingleton<IBundleEnvironment, PlainEnvironment>();
            services.TryAddSingleton<IDesktopIntegration, NoDesktopIntegration>();

            // No portal here either. Reading the screen means the screen recording
            // permission, which an eyedropper does not warrant.
            services.TryAddSingleton<IScreenColour, NoScreenColour>();

            // Drawn is not offered here. BeginResizeDrag is a no operation on macOS and
            // WindowDecorations.None drops the resizable style mask, so a window Kitbash
            // framed itself could not be resized by anything.
            services.TryAddSingleton(new WindowChromeRule(WindowChromeKind.Overlay));

            // No drawn frame here, so no window ever carries a gutter to describe.
            services.TryAddSingleton<IWindowShadow, NoWindowShadow>();

            return services;
        }

        throw new PlatformNotSupportedException(Unsupported);
    }

    public static IServiceCollection AddKitbashPlatform(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddKitbashIO();
        services.TryAddSingleton<IProcessRunner, ProcessRunner>();
        services.TryAddSingleton<IExecutableFinder, ExecutableFinder>();
        services.TryAddSingleton<IDesktopLauncherResolver, DesktopLauncherResolver>();
        services.TryAddSingleton(CreatePlatform);
        services.TryAddSingleton(CreateCommandFolder);
        services.TryAddSingleton<ISingleInstance>(provider => new SingleInstance(
            ApplicationPaths.ApplicationName,
            provider.GetRequiredService<IUserDirectories>(),
            provider.GetRequiredService<IFileSystem>(),
            provider.GetRequiredService<IEnvironment>()));

        return services;
    }

    /// <summary>
    /// Where a credential is kept for this person on this machine. Its own registration,
    /// so a tool that wants a token does not also take the process runner and the
    /// launcher lookup.
    /// </summary>
    public static IServiceCollection AddKitbashSecrets(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddKitbashIO();
        services.TryAddSingleton(CreateSecretStore);

        return services;
    }

    /// <summary>
    /// Where the programs Kitbash runs are on this machine. A person's override first
    /// and PATH behind it, so this is the only registration that makes the platform
    /// services depend on application settings, and only because where git is became a
    /// choice a person can make.
    /// </summary>
    public static IServiceCollection AddKitbashExternalTools(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddKitbashPlatform();
        services.AddKitbashApplicationStorage();
        services.TryAddSingleton<ExternalToolsSettingsSchema>();
        services.TryAddSingleton<IExternalTools, ExternalTools>();

        return services;
    }

    /// <summary>
    /// Reading a repository, following one so it stays current, and bringing one up to
    /// date. Needs the platform services, since all of it comes from running git.
    /// </summary>
    public static IServiceCollection AddKitbashGit(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddKitbashExternalTools();
        services.TryAddTransient<IDirectoryWatcher, DirectoryWatcher>();
        services.TryAddSingleton<GitEnvironment>();
        services.TryAddSingleton<IGitRunner, GitRunner>();
        services.TryAddSingleton<IGitStatusReader, GitStatusReader>();
        services.TryAddSingleton<IGitUpdater, GitUpdater>();
        services.TryAddSingleton<IGitCloner, GitCloner>();
        services.TryAddSingleton<IGitStatusMonitor, GitStatusMonitor>();
        services.TryAddSingleton<GitPatchReader>();
        services.TryAddSingleton<GitPatchWriter>();
        services.TryAddSingleton<IGitFileStatusReader, GitFileStatusReader>();
        services.TryAddSingleton<IGitHistoryReader, GitHistoryReader>();
        services.TryAddSingleton<IGitDiffReader, GitDiffReader>();
        services.TryAddSingleton<IGitStager, GitStager>();
        services.TryAddSingleton<IGitCommitter, GitCommitter>();
        services.TryAddSingleton<IGitBranches, GitBranches>();
        services.TryAddSingleton<IGitRefReader, GitRefReader>();
        services.TryAddSingleton<IGitSync, GitSync>();
        services.TryAddSingleton<IGitMerger, GitMerger>();
        services.TryAddSingleton<IGitBlobReader, GitBlobReader>();
        services.TryAddSingleton<IGitConflictReader, GitConflictReader>();
        services.TryAddSingleton<IGitMergeDrivers, GitMergeDrivers>();
        services.TryAddSingleton<IGitPatchApplier, GitPatchApplier>();
        services.TryAddSingleton<IWebContent, WebContent>();
        services.TryAddSingleton<IGitPatchDownloader, GitPatchDownloader>();

        return services;
    }

    /// <summary>
    /// The list of workspaces this person has added, and which one is open. Builds on
    /// application state, since the list follows the user rather than a workspace.
    /// </summary>
    /// <summary>
    /// Reading what Godot has published. Takes <see cref="ApplicationPaths"/>, so
    /// <see cref="AddKitbashApplicationStorage"/> goes in first.
    /// </summary>
    public static IServiceCollection AddKitbashEngines(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IWebContent, WebContent>();
        services.TryAddSingleton<EngineCatalogue>();
        services.TryAddSingleton<IEngineCatalogue>(provider => provider.GetRequiredService<EngineCatalogue>());
        services.TryAddSingleton<IEngineRepositories, EngineRepositories>();
        services.TryAddSingleton<IEngineStore, EngineStore>();
        services.TryAddSingleton<EngineDownloads>();
        services.TryAddSingleton<IEngineInstaller, EngineInstaller>();
        services.TryAddSingleton<IEngineTemplates, EngineTemplates>();
        services.TryAddSingleton<IRunningPrograms, RunningPrograms>();
        services.TryAddSingleton<IEngineUpdater, EngineUpdater>();
        services.AddKitbashExternalTools();
        services.TryAddSingleton<IGodotBuildLog, GodotBuildLog>();
        services.TryAddSingleton<ICompilerServer, CompilerServer>();
        services.TryAddSingleton<IGodotLauncher, GodotLauncher>();
        services.TryAddSingleton<IEngineCommand, EngineCommand>();
        services.TryAddSingleton<IProjectFileRouter, ProjectFileRouter>();
        services.AddKitbashGodotProjects();
        services.AddEngineFiles();

        return services;
    }

    /// <summary>
    /// Reading a Godot project and working out which installed engine answers it. Needed
    /// by the engines page and by workspace naming, which both read the same file.
    /// </summary>
    public static IServiceCollection AddKitbashGodotProjects(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddKitbashApplicationStorage();
        services.TryAddSingleton<WorkspaceGodotSettingsSchema>();
        services.TryAddSingleton<IEngineRepositoryList, EngineRepositoryList>();
        services.TryAddSingleton<IGodotProjectReader, GodotProjectReader>();
        services.TryAddSingleton<IGodotImports, GodotImports>();
        services.TryAddSingleton<IEngineRequirementReader, EngineRequirementReader>();
        services.TryAddSingleton<IEngineResolver, EngineResolver>();
        services.AddGodotUserFolder();

        return services;
    }

    /// <summary>
    /// Where a running game keeps its user folder is the other part of Godot that differs per
    /// OS, and this is the other place here that tests for one.
    /// </summary>
    private static IServiceCollection AddGodotUserFolder(this IServiceCollection services)
    {
        if (OperatingSystem.IsWindows())
        {
            services.TryAddSingleton<IGodotUserFolder, WindowsGodotUserFolder>();

            return services;
        }

        if (OperatingSystem.IsLinux())
        {
            services.TryAddSingleton<IGodotUserFolder, LinuxGodotUserFolder>();

            return services;
        }

        if (OperatingSystem.IsMacOS())
        {
            services.TryAddSingleton<IGodotUserFolder, MacGodotUserFolder>();

            return services;
        }

        throw new PlatformNotSupportedException(Unsupported);
    }

    /// <summary>
    /// The one part of engine handling that differs per OS. One of the places in this file
    /// that test the running OS, and the file is still the only one allowed to.
    /// </summary>
    private static IServiceCollection AddEngineFiles(this IServiceCollection services)
    {
        if (OperatingSystem.IsWindows())
        {
            services.TryAddSingleton<IEngineFiles, WindowsEngineFiles>();

            return services;
        }

        if (OperatingSystem.IsLinux())
        {
            services.TryAddSingleton<IEngineFiles, UnixEngineFiles>();

            return services;
        }

        if (OperatingSystem.IsMacOS())
        {
            services.TryAddSingleton<IEngineFiles, MacEngineFiles>();

            return services;
        }

        throw new PlatformNotSupportedException(Unsupported);
    }

    public static IServiceCollection AddKitbashWorkspaces(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddKitbashApplicationStorage();
        services.AddKitbashGodotProjects();
        services.TryAddSingleton<IWorkspaceNameResolver, WorkspaceNameResolver>();
        services.TryAddSingleton<IWorkspaceScaffold, WorkspaceScaffold>();
        services.TryAddSingleton<IWorkspaceRegistry, WorkspaceRegistry>();
        services.TryAddSingleton<IWorkspaceSettingsFactory, WorkspaceSettingsFactory>();

        return services;
    }

    /// <summary>
    /// Making a workspace from nothing, and what a link calls one. Both run git as well as
    /// reading the list, so this takes git and the Godot project writer too.
    /// </summary>
    public static IServiceCollection AddKitbashWorkspaceCreation(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddKitbashWorkspaces();
        services.AddKitbashGit();
        services.AddEngineFiles();
        services.TryAddSingleton<IGitInitializer, GitInitializer>();
        services.TryAddSingleton<IGodotProjectWriter, GodotProjectWriter>();
        services.TryAddSingleton<IWorkspaceMaker, WorkspaceMaker>();
        services.TryAddSingleton<IWorkspaceLinkNames, WorkspaceLinkNames>();

        return services;
    }

    /// <summary>Workspace discovery, for callers that do not yet know which workspace they are in.</summary>
    public static IServiceCollection AddKitbashWorkspace(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddKitbashIO();
        services.TryAddSingleton<IWorkspaceLocator, WorkspaceLocator>();

        return services;
    }

    /// <summary>
    /// What this app has opened before, kept in its own state file. The store keeps the
    /// list and the app decides what belongs on it.
    /// </summary>
    /// <param name="scope">
    /// Which state file the list lands in. A tool passes its own scope, so two tools
    /// never share a list.
    /// </param>
    public static IServiceCollection AddKitbashRecentProjects(
        this IServiceCollection services,
        SettingsScope scope)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddKitbashApplicationStorage();
        services.TryAddSingleton(new RecentProjectsOptions(scope));
        services.TryAddSingleton<IRecentProjects, RecentProjects>();

        return services;
    }

    /// <summary>
    /// What this user's Kitbash keeps on this machine. Settings, state and the cache
    /// directory. Available without a workspace, so all of it can be read at startup.
    /// </summary>
    public static IServiceCollection AddKitbashApplicationStorage(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddKitbashIO();
        services.TryAddSingleton<ApplicationPaths>();
        services.TryAddSingleton<ISettingsValueConverter, SettingsValueConverter>();
        services.TryAddSingleton<ISettingsDocumentStore, TomlSettingsDocumentStore>();
        services.TryAddSingleton<ISettingsRepair, SettingsRepair>();
        services.TryAddSingleton<IApplicationSettings, ApplicationSettings>();
        services.TryAddSingleton<IApplicationState, ApplicationState>();
        services.TryAddSingleton<WindowSettingsSchema>();
        services.TryAddSingleton<IWindowSettings, WindowSettings>();

        // The schema alone, so a settings window can draw the page without the lookup
        // behind it. AddKitbashExternalTools is what puts IExternalTools over it.
        services.TryAddSingleton<ExternalToolsSettingsSchema>();
        services.TryAddSingleton<GodotSettingsSchema>();
        services.TryAddSingleton<IGodotSettings, GodotSettings>();
        services.TryAddSingleton<WorkspacesSettingsSchema>();
        services.TryAddSingleton<IWorkspacesSettings, WorkspacesSettings>();

        return services;
    }

    /// <summary>
    /// What a settings window is built over: the stores a page can stand on, the read
    /// that names its layer, and the write that saves a page at once.
    /// </summary>
    public static IServiceCollection AddKitbashSettingsSchema(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddKitbashApplicationStorage();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ISettingsHome, ApplicationSettingsHome>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ISettingsHome, ApplicationStateHome>());
        services.TryAddSingleton<ISettingsInspector, SettingsInspector>();
        services.TryAddSingleton<ISettingsWriter, SettingsWriter>();

        return services;
    }

    /// <summary>
    /// The workspace half of a settings window for an app that holds a list of them,
    /// which is the launcher. Every workspace a person has added becomes a place, so the
    /// window lists them all rather than following whichever one is open. An app that
    /// opens one workspace and keeps it calls <see cref="AddKitbashSettings"/> instead.
    /// </summary>
    public static IServiceCollection AddKitbashKnownWorkspaceSettings(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddKitbashWorkspaces();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ISettingsHome, KnownWorkspacesSettingsHome>());

        return services;
    }

    /// <summary>Settings for one workspace. Find it first with <see cref="IWorkspaceLocator"/>.</summary>
    public static IServiceCollection AddKitbashSettings(this IServiceCollection services, WorkspacePaths paths)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(paths);

        services.AddKitbashIO();
        services.TryAddSingleton(paths);
        services.TryAddSingleton<ISettingsValueConverter, SettingsValueConverter>();
        services.TryAddSingleton<ISettingsDocumentStore, TomlSettingsDocumentStore>();
        services.TryAddSingleton<ISettingsService, WorkspaceSettingsService>();

        // Contributed whether or not a schema is in use, since an unresolved home costs
        // nothing and this is the only place that knows a workspace is known.
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ISettingsHome, WorkspaceSettingsHome>());

        return services;
    }

    /// <summary>
    /// Opening a workspace in a program a person already has. Over the external tools,
    /// since finding Git Bash on Windows means knowing where git is.
    /// </summary>
    public static IServiceCollection AddKitbashWorkspaceOpeners(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddKitbashExternalTools();
        services.TryAddSingleton<JetBrainsToolbox>();
        services.TryAddSingleton<IWorkspaceFileFinder, WorkspaceFileFinder>();
        services.TryAddSingleton<IOpenerArguments, OpenerArguments>();
        services.TryAddSingleton<ICustomOpeners, CustomOpeners>();
        services.TryAddSingleton<IHiddenOpeners, HiddenOpeners>();
        services.TryAddSingleton(CreateOpenerFinder);
        services.TryAddSingleton<IWorkspaceOpeners, WorkspaceOpeners>();

        return services;
    }

    /// <summary>
    /// Another place in this file that tests the running OS. Nothing about the registry
    /// needs the version test the secret store has, since its annotation carries no version.
    /// </summary>
    private static IWorkspaceOpenerFinder CreateOpenerFinder(IServiceProvider provider)
    {
        var fileSystem = provider.GetRequiredService<IFileSystem>();
        var environment = provider.GetRequiredService<IEnvironment>();
        var executables = provider.GetRequiredService<IExecutableFinder>();
        var toolbox = provider.GetRequiredService<JetBrainsToolbox>();

        if (OperatingSystem.IsWindows())
        {
            return new WindowsWorkspaceOpenerFinder(
                environment,
                fileSystem,
                executables,
                provider.GetRequiredService<IProcessRunner>(),
                provider.GetRequiredService<IExternalTools>(),
                toolbox);
        }

        if (OperatingSystem.IsLinux())
        {
            return new LinuxWorkspaceOpenerFinder(executables, environment, fileSystem, toolbox);
        }

        // Bundles are found by looking, so this one wants neither PATH nor a process.
        if (OperatingSystem.IsMacOS())
        {
            return new MacWorkspaceOpenerFinder(environment, fileSystem, toolbox);
        }

        throw new PlatformNotSupportedException(Unsupported);
    }

    /// <summary>
    /// Where this person's own commands go. Linux and macOS share the folder and the link,
    /// and differ only in whether anything may put the folder on PATH.
    /// </summary>
    private static ICommandFolder CreateCommandFolder(IServiceProvider provider)
    {
        var files = provider.GetRequiredService<IFileSystem>();
        var environment = provider.GetRequiredService<IEnvironment>();
        var paths = provider.GetRequiredService<IPathRules>();

        if (OperatingSystem.IsWindows())
        {
            return new WindowsCommandFolder(files, environment, provider.GetRequiredService<IUserDirectories>(), paths);
        }

        var bundle = provider.GetRequiredService<IBundleEnvironment>();
        var processes = provider.GetRequiredService<IProcessRunner>();

        if (OperatingSystem.IsLinux())
        {
            return new UnixCommandFolder(files, environment, bundle, processes, paths, new UnaskedPath());
        }

        if (OperatingSystem.IsMacOS())
        {
            return new UnixCommandFolder(files, environment, bundle, processes, paths, new MacPathsRequest(processes));
        }

        throw new PlatformNotSupportedException(Unsupported);
    }

    private static IPlatformServices CreatePlatform(IServiceProvider provider)
    {
        var fileSystem = provider.GetRequiredService<IFileSystem>();
        var processes = provider.GetRequiredService<IProcessRunner>();

        if (OperatingSystem.IsWindows())
        {
            return new WindowsPlatform(fileSystem, processes);
        }

        if (OperatingSystem.IsLinux())
        {
            return new LinuxPlatform(
                fileSystem,
                processes,
                provider.GetRequiredService<IDesktopLauncherResolver>(),
                provider.GetRequiredService<IExecutableFinder>());
        }

        if (OperatingSystem.IsMacOS())
        {
            return new MacPlatform(fileSystem, processes);
        }

        throw new PlatformNotSupportedException(Unsupported);
    }

    /// <summary>
    /// The last place in this file that tests the running OS. The constants come from
    /// the project file, which drops the store a runtime is not being built for.
    /// </summary>
    private static ISecretStore CreateSecretStore(IServiceProvider provider)
    {
        // Outside both blocks below, since an osx build defines neither constant and this
        // store needs no package of its own.
        if (OperatingSystem.IsMacOS())
        {
            return new UnavailableSecretStore();
        }

#if KITBASH_WINDOWS_SECRETS
        // The version is the credential package's own floor, which CA1416 makes this test
        // rather than the plain Windows one every other factory here uses.
        if (OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600))
        {
            return new WindowsSecretStore();
        }
#endif

#if KITBASH_LINUX_SECRETS
        if (OperatingSystem.IsLinux())
        {
            return new LinuxSecretStore(provider.GetRequiredService<IEnvironment>());
        }
#endif

        throw new PlatformNotSupportedException(Unsupported);
    }
}
