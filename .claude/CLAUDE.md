# Kitbash

Cross platform desktop app hosting designer facing tools for the Godot game project
this app serves.

The point of this app existing outside Godot: the Godot editor's inspector and
save/load behavior are awkward for authoring gameplay data, and designers should
be able to work without the editor open.

## Cross platform is a requirement, not a goal

Every change is written for Windows, for Linux and for macOS, and on Linux for any
distribution and any desktop. Development happens on one machine, so the other two are
never the ones being looked at. They are still the ones that break.

Before writing anything that touches the filesystem, the environment, a path, a
process, a window or a user visible directory, answer three questions:

1. **What does the other OS do here?** If the answer differs, it goes behind an
   interface with one implementation per OS, chosen by a factory in
   `KitbashCoreServices`. That file is the only place allowed to test the running
   OS. Never branch on the OS at a call site, and never assume a separator, a
   directory layout, a case sensitive filesystem or a shell.
2. **What does the other distribution do here?** Assume no particular distribution,
   package manager, init system, desktop or file manager. Read the standard, honor
   the environment variable, and probe for what is installed rather than naming one
   thing. `DesktopLauncherResolver` is the shape to copy: a list of candidates, the
   first one present wins, and a message that lists what was tried when none are.
3. **What happens when it is not there?** A variable can be unset, empty, relative or
   nonsense. A directory can be missing. A program can be absent. Each of those has a
   defined answer, and the answer is never a crash.

Sandboxes count as distributions. Flatpak and Snap move every user directory, and
they say so through the standard variables, so code that reads the variable works and
code that hardcodes a path does not.

State the assumption in a comment when behavior is pinned to something external, such
as a spec rule or a variable a platform always sets. Verify what can be verified here,
and say plainly what could not be tested on this machine, which is a Mac.

## Comment and documentation style

Applies to code comments, XML docs, markdown, and anything else written as prose.

- No semicolons.
- No hyphenated words. Write "read only", not the hyphenated form. Identifiers,
  paths, and package names keep their real spelling.
- No em dashes.
- Keep language simple. Short sentences.
- Write for maintenance. Say what a reader needs in order to change the code safely.

### A comment is short and it is for the next developer

**Two lines is normal and four is the limit.** Anything longer is not a comment, it
is documentation, and it belongs in `.claude/`. A file is read hundreds of times and
a rationale is needed once.

**No `<remarks>` blocks. No `<para>` tags.** A `<summary>` of one or two lines is the
whole XML doc, and a summary that wants a paragraph break has already outgrown the
file it is in. `<param>`, `<returns>` and `<exception>` are fine, one line each. A
short `<example>` is fine on a public type somebody has to call from outside.

**Never write the conversation into the code.** No account of what was tried, what
was measured, what a design page says, what was decided, or why one approach beat
another. None of that helps somebody change the code, and all of it goes stale the
moment the code moves. The code says what it does. `.claude/` says why.

Phrases that mean a comment should not exist, or should be one plain sentence
instead: "Measured", "The design draws", "This is deliberate", "was tried", "on
purpose", "the whole reason", "which is why", "rather than", "so a person".

**Say the thing the code cannot say.** That is the only test worth applying:

- a unit, a range, or an encoding
- an obligation on the caller, such as a thread or an order
- an external behaviour being relied on, named plainly, such as a spec rule or a
  variable a platform always sets
- a workaround for a framework bug, with what breaks if it is removed

If none of those apply, write no comment and let the names carry it.

```csharp
// Godot writes this only when a person closes the editor, so it is often absent.
private string? ReadLayout(string file) => ...

// Wrong. This is documentation wearing a comment's clothes.
/// <remarks>
/// **No layout file is the ordinary case, not a problem.** Godot writes it when a
/// person closes the editor, so a project that has only ever been imported has
/// none, and a fresh clone has none either. Measured on the probe project ...
/// </remarks>
```

Markdown in `.claude/` is where the long form lives, and it has no length limit.
That is the trade. Move prose there rather than deleting knowledge.
## User facing copy

Applies to every string a person reads in the app. Labels, buttons, tooltips,
menu items, headings, placeholders, status text, error messages, dialogs.

- No em dashes.
- No semicolons. Split the sentence instead.
- Avoid hyphenated words. Reword rather than hyphenate. Proper names and product
  names keep their real spelling.
- Keep it short. A label is a few words, a message is a sentence.
- No special characters. No middle dots, arrows, ellipsis characters, bullets or
  anything else decorative. Ordinary letters, digits and plain punctuation only,
  unless asked for one directly.

## Code

No static classes, so collaborators stay replaceable. Two exceptions:

- A container for extension methods must be static. There are two, one per library:
  `KitbashCoreServices` and `KitbashUiServices`.
- Static factory methods on an instance type are fine, such as `WebAddress.Parse`
  and `ToolActivationResult.Failure`.

Dependencies arrive through the constructor. Nothing builds a collaborator inside a
method, and nothing reaches for ambient state. Filesystem access goes through
`IFileSystem` and environment variables through `IEnvironment`.

## Composition

Microsoft.Extensions.DependencyInjection. Each executable is its own composition root
and builds one provider at startup. `App.BuildServices` is the launcher's.

Core exposes registration methods rather than a container of its own:

- `AddKitbashIO` filesystem, environment, user directories, path display
- `AddKitbashPlatform` the services that differ per OS
- `AddKitbashSecrets` where a credential is kept for this person on this machine
- `AddKitbashApplicationStorage` settings, state and the cache for this machine
- `AddKitbashWorkspaces` the list of workspaces a person has added
- `AddKitbashWorkspaceCreation` making one from nothing, which also takes git and Godot
- `AddKitbashWorkspace` workspace discovery
- `AddKitbashRecentProjects(scope)` what this app has opened before
- `AddKitbashSettings(paths)` settings for one workspace

`Kitbash.Ui` exposes one of its own, `KitbashUiServices`:

- `AddKitbashToasts` the toast service, its clock and its settings
- `AddKitbashSettingsWindow` the settings window, over whatever schema is registered
- `AddKitbashProjectsWindow` the welcome window, over whatever `IProjectKind` is registered

They use `TryAdd`, so calling several is safe and a caller can substitute any service
by registering its own first.

**Both libraries are published to `nuget.crit.gg`** at the launcher's version by the release
workflow, so a tool in another repository takes them by `PackageReference`. The
`kitbash-updates` skill has the job.

`Kitbash.Ui` takes `Microsoft.Extensions.DependencyInjection.Abstractions` for that, so
the library asks for the contract and the application still picks the container.
`Kitbash.Core` already takes the same package. It also takes `CommunityToolkit.Mvvm`,
which the settings window's view models are the only user of.

## Commits

Commits have one author, the user. Never add a coauthor trailer and never list the
agent as an author.

## Layout

```
Kitbash.slnx
src/Kitbash.Core/    what a tool and the launcher share: IO, settings, workspaces, git, Godot
src/Kitbash.Ui/      the look: tokens, type, control themes, fonts, the window shell
src/Kitbash.Gallery/ every control, live, for building and checking the library
src/Kitbash/         the launcher app, Avalonia 12
src/tools/           one project per tool, empty until the first tool is named
tests/               one test project per library, xunit v3
```

**Kitbash** is the launcher and is its own executable. `Kitbash` is also the
project name prefix for anything above the tool level. Tools are separately named
products and are not prefixed.

**`Kitbash.Ui`** is the look, shared by the launcher and every tool. It references
Avalonia and `Kitbash.Core`, and the reference only ever points that way, so the
contract stays free of a UI framework. A consumer takes one line:

```xml
<StyleInclude Source="avares://Kitbash.Ui/Themes/KitbashTheme.axaml" />
```

That brings the tokens, the type scale, the icons and the window shell. Nothing outside
`Themes/Tokens.axaml` writes a colour, a size or a radius. Names say what a value is for
rather than what it looks like, and two names may share a value when they are genuinely
different roles, which is noted in the file where it happens.

**There are two densities and dense is the default.** An app that browses rather than edits
takes a second line after that one:

```xml
<StyleInclude Source="avares://Kitbash.Ui/Themes/KitbashComfortable.axaml" />
```

It holds twenty three geometry keys and nothing else. **Density is geometry, so no colour and
no font size is ever in it**, and the type scale is the same at both. The `kitbash-controls`
skill has the set and the one trap, which is that a pixel width a view pins does not scale
with the control inside it.

Everything a consumer names lives in one namespace, `Kitbash.Ui.Controls`, so a view
declares one xmlns:

```xml
xmlns:ui="clr-namespace:Kitbash.Ui.Controls;assembly=Kitbash.Ui"
```

## Where the rest of the rules are

This file holds only what governs every change. Everything else is a skill under
`.claude/skills/`, loaded when the work touches it, so a session does not carry the
whole rulebook to fix a typo.

**Read the skill before changing anything in its area.** Each one is the rules for a
part of the app, and each is the only place those rules are written.

| Skill | Read it before |
|---|---|
| `kitbash-controls` | any `ControlTheme`, button, input, icon or the status bar |
| `kitbash-surfaces` | panels, the depth ramp, lists, trees, tabs, overlays, docking |
| `kitbash-toasts` | raising a toast or drawing an alert |
| `kitbash-windows` | a window or dialog, or work that touches a disk on the UI thread |
| `kitbash-settings` | a setting, a schema, the settings window, or per user storage |
| `kitbash-platform` | the filesystem, the environment, a path or a process |
| `kitbash-graphs` | the node graph canvas, nodes, wires or anything under `Kitbash.Ui/Graphs` |
| `kitbash-gpu` | drawing with a GPU, or anything under `Kitbash.Ui/Gpu` |
| `kitbash-godot` | engine matching or launching a project |
| `kitbash-git` | anything that runs git |
| `kitbash-updates` | `Program.cs`, the update path, `build/release.sh` or the release workflow |
| `kitbash-appmark` | any app icon, the launcher's under `icons/` included, or anything under `tools/appmark/` |

Deeper reference, read when a skill sends you there or when the framework itself is
the problem:

- `.claude/avalonia.md` Avalonia 12 behaviour, measured here. Most material online
  still describes 11. Read it before working on views, styling or window chrome.
- `.claude/dotnet.md` the .NET and toolchain notes
- `.claude/godot-engines.md` how engine builds are named, downloaded and installed
- `.claude/plans/tool-distribution.md` where a tool comes from, how it is installed and
  how it is kept current. Read before touching anything under `Kitbash/Tools` or the tools
  page.
- `.claude/plans/tool-scripts.md` a tool that is a script: how it reports progress, what a
  form asks for before it runs, and how the answers become its arguments. Read before
  touching the manifest reader, either tool dialog or anything about running one.
- `.claude/plans/engine-repositories.md` Godot builds from somewhere other than the Godot
  project, such as a team's fork on GitHub releases, and what could not be tested here. Read
  before changing engine identity, pins or the engine catalogue.
- `.claude/plans/external-tools.md` what the Open in button was ported from and what could
  not be tested here. Read before touching `Platform/Openers` or either opener finder.
- `.claude/plans/deep-links.md` the `kitbash://` links, what each verb does, how each desktop
  registers the scheme and how the link reaches the running copy. Read before touching
  `IDesktopIntegration`, `ISingleInstance`, `DeepLink` or `LauncherWindow.FollowAsync`.
- `.claude/plans/project-files.md` opening a `project.godot` from the desktop: a workspace's
  own project goes the workspace way, any other starts in the engine it asks for with nothing
  first. Read before touching `IProjectFileRouter` or the file half of `IDesktopIntegration`.
- `.claude/plans/projects-window.md` the welcome window every app opens with, what the app
  gets to define about it and where it departs from the design. Read before touching
  `Kitbash.Ui/Projects` or `Kitbash.Core/Projects`.
- `.claude/plans/splash-window.md` the window an app starts behind, why it depends on no
  styles at all and what that forbids. Read before touching `SplashWindow` or
  `SplashBackdrop`.
- `.claude/plans/patch-apply.md` the git menu's Apply patch: the stash, `git am` and pop
  sequence, every outcome, and how in progress work is kept. Read before touching
  `IGitPatchApplier` or `ApplyPatchDialog`.
- `.claude/plans/node-graph.md` the node graph: what the library owns, what an app owns, the
  performance rules and what is not built. The `kitbash-graphs` skill is the short form.
- `.claude/plans/hoard-controls.md` the thirteen controls the library still lacks, taken
  from the asset tool designs. Read before building any of them.
- `.claude/plans/` the twelve design stages and the plans not yet started

**A new rule goes in the skill it belongs to, not here.** This file grows only when a
rule applies to every file in the repository. If a skill has no home for it, add a
skill rather than a section here.
## Commands

```
dotnet build
dotnet run --project src/Kitbash
dotnet test
```

A runtime identifier cannot be passed to the solution, only to a project.

```
dotnet publish src/Kitbash/Kitbash.csproj -r win-x64 --self-contained
dotnet publish src/Kitbash/Kitbash.csproj -r linux-x64 --self-contained
dotnet publish src/Kitbash/Kitbash.csproj -r osx-arm64 --self-contained
```

Releasing is `build/release.sh <feed directory> [linux|win]`, which does the first two and
packs each into a Velopack feed. It needs `dotnet tool install -g vpk`. `vpk` cross
compiles between Windows and Linux, so one machine builds both, and the version comes from
`<Version>` in `Directory.Build.props` rather than being typed again. **There is no macOS
branch yet**, and it needs its own runner, since `vpk [osx] pack` is not a command at all off
a Mac. The `kitbash-updates` skill has the rest.

Set `updates.feed` to that directory to watch a real update happen. A copy started with
`dotnet run` never updates itself, whatever the feed says.

## Stack

- .NET 10, Avalonia 12.1.1, CommunityToolkit.Mvvm 8.4.2, Tomlyn 2.10.1, Velopack 1.2.0,
  Humanizer.Core 3.0.10, Microsoft.Extensions.DependencyInjection 10.0.10, Dock 12.1.0
- Avalonia 12 changed a lot from 11 and most material online still describes 11.
  Read `.claude/avalonia.md` before working on views, styling or window chrome.
- Velopack is the launcher's alone. Neither library takes it, because a tool never checks
  for its own update. `VelopackApp.Build().Run()` has to stay the first statement in
  `Main`, since Velopack reruns the binary with hook arguments and exits from inside it.
- Dock for Avalonia 12.1.0 is `Kitbash.Ui`'s, and it is the one third party control package
  here. It brings `Dock.Serializer.Newtonsoft` with it, and so Newtonsoft.Json 13.0.4, because
  Dock's own System.Text.Json serializer cannot write a layout that has been through
  `InitLayout`. A consumer that docks takes a second style include. The `kitbash-surfaces`
  skill has the rest.
- Tomlyn 2.10 is a redesign. The old `Toml` static class is gone, replaced by
  `TomlSerializer` with a `System.Text.Json` style API.
- Humanizer writes the English a person reads: plurals that agree with a count, and a
  timestamp as how long ago it was. **It is `Humanizer.Core`, not `Humanizer`.** The meta
  package carries a satellite assembly per language, and nothing here is translated.
  `Kitbash.Core` does not reference it, so it goes in each executable that needs it and
  the contract stays on Tomlyn alone.

## Status

Scaffolding, on the Slate design. The launcher lists the three placeholder tools the
registry holds and opening one reports that it is not built. No tool is implemented, and
no file format or Godot integration work has started.

**macOS runs.** `osx-arm64` is a third runtime identifier, `Kitbash.Core/Platform/MacOS`
holds the five services that differ, and the whole suite passes on a Mac.

**There are three window frames now, not two.** `WindowChromeKind` is `Drawn`, `Desktop` or
`Overlay`, and `WindowChromeRule` in Core says which one `window.nativeChrome` off means on
this desktop, so no UI file asks about the OS. macOS gets `Overlay`, the system traffic lights
over an extended client area, and **`Drawn` is not offered there**, since `BeginResizeDrag`
is a no operation on that backend and `WindowDecorations.None` drops the resizable style
mask, so a window Kitbash framed itself could not be resized at all. A dialog now opens with
`ShowFor` so it wears its owner's frame.

**The drawn frame's shadow gutter no longer counts as the window's edge, on X11.**
`IWindowShadow` in Core declares it through `_GTK_FRAME_EXTENTS`, which KWin, Mutter and
the rest subtract before they snap, tile or maximize, so a snapped window sits on the edge
it snapped to rather than 12 away from it. The number is the window's own `Padding`, so the
maximized style that gives the gutter up gives the declaration up with it. **Windows and
macOS declare nothing**: neither has a shadow extent to describe, and the Windows answer is
to carry no gutter at all, which is not built. Verified end to end against KWin under
XWayland. The `kitbash-platform` skill has it and `.claude/avalonia.md` has why Avalonia
supplies none of it.

**macOS packs too.** `build/release.sh <feed> osx` builds the bundle, the portable zip and the
pkg, `icons/icon.icns` is committed with `tools/icon_builder/icns.sh` to regenerate it, and
the release workflow has a job on a macOS runner, since `vpk` registers `[osx] pack`
only when it is itself on a Mac. **Nothing is signed or notarized on macOS**, which costs a
person a trip through System Settings on first install. No update has been taken yet. The
`kitbash-updates` skill has the rest.

**`kitbash://` links open the launcher.** **None of them clones or installs anything on its
own**, and only a workspace link starts anything: `clone` fills the clone dialog, `settings/<pageId>` opens the
settings window on a page, `engine/<version>` reveals that build on the engines page, and
`tools/repository?add=` asks in a dialog before the global list gains anything, since that is
how a program gets onto the machine. `tool/<id>` scrolls to a card. `git/patch?url=&workspace=`
downloads a patch over https into Apply patch for the workspace that name means, its team
name, Godot project name or first commit, and applies nothing until Apply is pressed.
`workspace/<name>` opens that workspace by the same name, and `/edit`, `/edit?build=false` and
`/play` then start the engine straight away, only on a matched engine, while `/rebuild` asks
first. Copy patch link in the git menu writes the first kind and Copy link on the engine menu
writes the second, both behind the Show developer features setting. Windows writes a per user
registry key, Linux puts `%u` and a `MimeType` line in the desktop entry it already wrote and
names itself in `mimeapps.list`, and macOS declares `CFBundleURLTypes` in an `Info.plist`
`build/release.sh` now writes whole. **Windows and Linux start a second copy with the link as
an argument**, so `ISingleInstance` carries it to the copy that is already running, while
macOS raises an activation instead. **A second copy also exits cleanly now**, where it used to
dump core after handing over. Verified end to end on Linux with two real copies. Copy patch link and Copy link
are the link makers so far, and `.claude/plans/deep-links.md` has the whole of it.

**A `project.godot` opens from the desktop.** Kitbash is always offered in Open with and is
the default only when `launcher.projectFiles.default` says so. A workspace's own project opens
the way the `/edit` link does. Any other is started in the installed engine its version and
C# flag ask for, with no build, no import and no workspace added, and nothing else stands in.
Linux defines the type under the data root and builds the database itself. **macOS cannot be
made the default yet, and neither the Windows nor the macOS half has been run.**
`.claude/plans/project-files.md` has the whole of it.

**The launcher installs and updates itself, and updates are on.** Velopack packages it,
`build/release.sh` publishes each runtime, and at start the app checks its feed and replaces
itself over a progress dialog before drawing anything. A push to main publishes to the
Backblaze bucket behind `updates.kitbash.run` through `.github/workflows/release.yml`, which
works the version out from git rather than from a tracked file. **There is a publish job per
channel**, since vpk pins two of the three to an OS. **One launcher at a time is enforced**,
and a second copy brings the first forward rather than opening. `KITBASH_MANY_LAUNCHERS`
turns that off for working on the app.

**The Windows packages are signed with Azure Artifact Signing.** One argument to `vpk pack`,
a federated credential rather than a secret, and vpk carries signtool and the dlib itself. It
runs on `win-runner-x64`, because vpk offers the option only when it is itself on Windows.
**It does not stop SmartScreen**, which builds against a file hash over downloads and which no
certificate on sale skips any more. What it buys is a dialog that names the publisher. The
`kitbash-updates` skill has the whole of it.

The pack id is `Kitbash`, so on Windows the install root is `%LocalAppData%\Kitbash` and
Velopack's uninstaller deletes the whole of it. **Nothing a person owns is in there**:
state and cache are under `%LocalAppData%\KitbashData`, which is what had to happen before
tools could be installed.

The app was moved to the Slate design in the thirteen stages under `.claude/plans/`. **The
numbers are the order**, and every stage depended only on lower ones, so the plan ran
straight through. Each stage file records what it built and where it departed from the
design.

**All thirteen stages are done.** `Kitbash.Ui` carries the Slate tokens, the type scale, the 56
icons, the window shell, the activity rail, every overlay surface, the depth ramp, the
settings window, and every control theme: five button kinds, the split
button, the dropdown button, the chip, the badge, the status pill, the progress bar, the
panel, the expander, the splitter, the collapsing sidebar, the text fields, the search
field, the path field, the checkbox, the radio, the toggle, the segmented row, the slider, the spinbox, the
combo box, the hyperlink, the list row, the tree, the tabs, the toast, the alert, both data
grids, the pager, the scrollbar, docking, and the colour picker.

**The colour picker is built and it is one body in two hosts.** `ui:ColorPicker` floats as a
card with a Cancel and Apply footer, `IsInPanel` drops the frame and applies live, and
`ui:ColorField` is the well that opens it, which is what stage 8 was waiting for. Its value
is `ColorValue`, four floats, so a channel above 1 survives every mode, and the EV row is
what takes it there. Avalonia's own ColorPicker package was read and refused, since its
`Color` is four bytes.

**It is built against Godot's own picker and the numbers agree with it.** `scene/gui/color_picker.cpp`
in the 4.7.1 source is the reference: the base colour and stops rather than one colour, the
exposure multiplying in linear space, the third mode being Linear rather than the design's
RAW, allowing a channel to be typed past its ramp, the expression the text field falls back
to, the revert and overbright marks on the chip, and Godot's own hex forms and 146 colour
names, and all seven of its shapes. **The eyedropper is the desktop's own**: `IScreenColour`
in Core over the portal's PickColor, spoken over `Tmds.DBus.Protocol` because a portal request
dies with the connection that asked, and drawn only where a host supplies one that can pick,
so Windows has none. **Two of its features are not built**: palettes as files, and dragging a
colour between swatches.

**Docking is built and it is opt in.** `Kitbash.Ui` takes Dock for Avalonia and
`Themes/KitbashDocking.axaml` is a second line a consumer includes after `KitbashTheme`, so
the launcher, which docks nothing, carries none of it. Dock's own token layer does most of the
Slate look and six templates are replaced: the tool chrome and the tool control, so a tool
dock is one strip of tabs and buttons rather than two rows, both drop targets, the pinned
strip and its items, the splitter that draws the seam, and the floating window, which wears
the same drawn frame every Kitbash window has. `IDockLayoutStore` keeps a layout per person
per machine under the state directory, keyed by scope and view. The gallery's DOCKING section
is the harness.

**The scrollbar is themed and that is library wide.** Every scrollbar in the app was Fluent's
until stage 12, which is where it was noticed. Four lanes from the Surfaces design page, a
panel, a tracked one for a surface that scrolls both ways, a dense one and a well, chosen by
the inherited `ui:ScrollLane.Kind`.

**`ui:PathField` is built**, from the `Theme Slate - Path Field` design, which is outside
the twelve stages. It holds one path or none, browses for a file or a folder, filters both
the dialog and a typed path, takes a drop, and is what the settings window draws for every
setting carrying a `PathShapeRule`. The clone dialog uses it too.

**Both grids are built and they share one column model.** `ui:DataGrid` is a `ListBox` and
`ui:TreeDataGrid` is a `ui:Tree`, so neither writes virtualisation, selection or the row
states again. Sorting, grouping, inline edit, column resizing and the sideways header are all
real, and paging is `ui:GridPager`, a separate control, so a grid that never pages carries
none of it. The `kitbash-surfaces` skill has the rules.

**They were then hardened into a data entry surface, in the seven phases of
`.claude/plans/data-grid-hardening.md`, and all seven are done.** Ten defects fixed, a row
model that keeps one wrapper per item across a sort, a cell focus model and the whole keyboard
contract, a two level edit transaction, the clipboard, cell ranges and the fill handle, the
column power set with pinning and a chooser and saved column state, the in cell forms, the
validation surface, the three empty states, trimming with a tooltip, the selection action bar
and the automation peers. **Five switches and no more**: `SelectionUnit`, `BeginEditGestures`,
`EditUnit`, `CellActions` and `ColumnGestures`, and a feature is opt in only when it writes or
when it changes what an existing gesture already means. Two things are knowingly not built: a
column title does not trim, since it is measured with infinite width and fixing that moves the
sort caret, and the grid automation pattern itself, since Avalonia ships no `IGridProvider`.

The launcher is Slate throughout and holds no brush, hex, font size or radius of its own.
It is a shell now, a title bar over a rail and a page, carrying the workspaces page, the
workspace page, the Godot engines page and a settings window.

**There is a workspaces page.** Every workspace at once,
one card each, carrying the name, the path, the LOCAL or MISSING badge, the engine that
workspace asks for, the Open Project split button, the Open in button and a tools menu.
**Every button on a row acts on its own workspace and none of them switches**, so the git
strip, the engine strip and the tools page all stay where they were. **The name is the one
exception**: it is a `HyperlinkButton` in the card title's own type and ink, and clicking it
makes that workspace the open one and shows the workspace page. A folder that has gone has a
disabled name, since there is nothing to open. **Everything a row reports is gathered
when the page opens**, which is a walk per workspace, and a missing folder is not read at
all. **The tools button is on every row and greys where there is nothing to open**, since
the marks have to line up down the page, and it is the one button here that does not hide
itself. `LauncherPage` is the rail order and the page numbers in one place. **Two contracts
grew a per workspace half for it**, `IToolRepositoryList.ReadFor` and `IProvidedTools.For`,
since the old ones answered for the open workspace alone. **The launcher opens on the open workspace by default**, and `launcher.startPage` on the
Launcher settings page can make it open on this list instead. With no workspace open, or one
whose folder has gone, it opens here whatever the setting says. **A card carries no menu of its
own**: open folder, copy path, rename and remove stay in the switcher popover, and nothing
on this page marks which workspace is open, creates one, adds one or clones one.

**The launcher holds a `ToastHost`**, wired in `LauncherWindow` to the engines page's
`IToastService`, since installing an engine is the first thing it had worth reporting.
The one slow thing it does over a workspace, updating from git, still reports on itself in
the status bar in place, which is rule 8 of that row and not something a toast should take
over. The gallery is still where the toast service is exercised in full.

The git strip and the engine strip are both real and both read the open workspace.

**A branch that moves reloads the workspace.** A workspace's config is committed to its
repository, so switching branch, updating or merging can change its name, its links, the
engine it asks for and the tools it offers. The launcher watches the head through
`GitHeadTracker` and reads the whole workspace again on a move. An edit to the working
tree is not one. The `kitbash-git` skill has the rule.

**The tools page opens with the open workspace's own links.** A WORKSPACE LINKS section above
the tools, from the `Workbench Launcher` design, drawing whatever `workspace.links` names in
the workspace config. A row is a label, the workspace's own mark and the link mark that says
the click leaves Kitbash, and the address is the tooltip rather than a second line. **It is a
readout**: nothing on the page adds a link or takes one off, so a workspace naming none has
no section at all, and the empty state stands down for a workspace that has links and no
tools. The reader is `Kitbash/Workspaces/WorkspaceLinks`. The icon set gained `file` for it,
which is the design's own first row.

**The links are edited in the settings window, on a Links page under each workspace.** Both
layers, the team file that travels in a clone and the person's own, picked with the layer
picker every workspace page has. **This is the one key whose layers add up rather than one
winning**, so a person's links join the team's on the launcher instead of replacing them,
and a page can only ever change its own layer. The icon is picked from a dropdown of all 54
glyphs rather than typed. **Two things in the settings library had to change for it**:
`SettingsEditorRow.Editor` is now a factory over the place, since a home with a place per
workspace would otherwise share one editor across every page, and `ISettingsEditor` gained
`Layer`, since an editor reads its own files and has to know which. `WorkspaceLinksEditor`
holds both layers at once, so moving the picker loses nothing staged. The `kitbash-settings`
skill has the key, the contract and the rule that keeps a save from dropping a row somebody
typed half of.

**The engine strip has a second button, Open in external tool.** `IWorkspaceOpeners` in
Core finds the VS Code family, JetBrains Toolbox IDEs, Visual Studio through vswhere and
every terminal installed, and a person adds their own on the Open in settings page. **Any
tool it found can be hidden there too**, one toggle each, kept in `tools.hidden`. It
opens the workspace folder, or a `.sln` or `.code-workspace` found inside it. Ported from
SourceGit, and each tool wears its own brand PNG rather than a glyph, which is the one
place the launcher carries art the icon generator did not make. `tests/Kitbash.Tests` is a
third test project, headless, and it is where the menu and the button are checked. Read the
`kitbash-platform` skill and `.claude/plans/external-tools.md` before changing any of it.
**None of the Windows half has ever been executed.**

**`ui:TextDiff` reads a diff as text**, built for Splice and useful to any tool that shows
one. It is a read only AvaloniaEdit `TextEditor` with its rendering replaced, the way
SourceGit's is, so selecting and copying across lines is the editor's own and a run of lines
is still pickable for staging. Eight line kinds, the three every diff has and the four a merge
adds, the changed words inside a line worked out and lit, and a seam for syntax colouring that
the library ships nothing for. `Avalonia.AvaloniaEdit` is MIT and depends on `Avalonia` alone.
`tests/Kitbash.Ui.Tests` is the second test project, headless with real drawing.

**`Kitbash.Core/Git` is a whole git client's worth of plumbing now**, built for Splice and
useful to any tool: one shared runner, the file list, history, diffs, staging by hunk,
commits, branches, push and pull, and the three versions a conflict leaves. The launcher
uses none of it yet. **The repository has tests for the first time**, 97 of them in
`tests/Kitbash.Core.Tests`, each building a real repository in a temporary folder and
running the real git. Read the `kitbash-git` skill before touching any of it.

**The workspace popover is finished.** Each row's menu opens a folder, copies its path,
renames it and takes it off the list, and the footer creates a workspace, adds one from a
folder or clones one from git. The clone dialog runs `IGitCloner` and stays open until git
has finished, so what it hands back is a folder that is really there. Renaming and cloning
are covered by the `kitbash-platform` and `kitbash-git` skills.

**Creating a workspace is built, from the `New Workspace Dialog - Spec` design.**
`NewWorkspaceDialog` names it, places it, writes a Godot project into it or leaves it
empty, picks the engine and the renderer, and initialises git. `IWorkspaceMaker` in Core
does all of it and `IGodotProjectWriter` writes the four files Godot's own project dialog
writes, byte for byte where it can be. **It is built against `editor/project_manager/project_dialog.cpp`
in the 4.7.1 source**: the same validation, the same folder name rules, the same auto
folder behaviour behind Create folder, the same `project.godot` and `icon.svg` and
`.editorconfig`. It departs in three places, all the design's: the contents checkbox, so
the same dialog makes an empty workspace, a folder with files in it being an error rather
than a warning, and version control initialising a repository rather than only writing the
ignore files. Verified against a real engine: the generated project imported under 4.7.1
headless with no errors and nothing rewritten. Create folder is `create_dir` exactly, including
browse: the path field holds the parent plus the safe workspace name, the picker opens on
the parent, and a pick puts the name back on the end, so a person browses to the folder
they keep projects in. `ui:PathField.FolderName` is what carries that. **One thing is not
built**: no download size is shown beside a version that is not installed, since
`IEngineCatalogue` publishes none.

**`ToggleButton` is themed**, which the Create folder button is the first user of. It is
the secondary button with `:checked` taking the pressed fill, and it is in the gallery
beside the six kinds. The radio and the checkbox now put their mark where
`VerticalContentAlignment` says, so the renderer rows can sit it against the first line.

**The library carries the alternative styles the asset tool designs need.** Twelve of them,
none in the launcher, all in the gallery and all rendered headlessly against the real window:
`ToggleButton` gains `ghost` and `icon`, `Button` gains the quiet form of `icon danger`,
`CompactButton` gains `warn` and `warnGhost` for an alert's own actions, `ui:Chip` gains
`dot`, `accent` and a `ChipAddButton` beside it, `ui:Badge` gains `onMedia`,
`DropDownButton` gains `compact` and `mono`, `TextBox` gains `notes`, `ui:SearchBox` gains
`query`, `Expander` gains `trailingCaret`, `ui:DataGrid` gains `plain`, and
`Themes/Rows.axaml` holds the furniture a view puts inside a row. **The controls those pages
need that have no type to theme are not built** and are planned in
`.claude/plans/hoard-controls.md`.

**The library has two densities and dense is the default.** `Themes/KitbashComfortable.axaml`
is a second style include holding twenty three geometry keys, for an app that browses rather
than edits. Density is geometry alone: the type scale is the same at both, which the asset
designs confirm. The gallery's title bar toggles it live.

**The tools page is real and it installs.** Six of the seven steps in
`.claude/plans/tool-distribution.md` are built. A tool comes from a repository, GitHub
releases is the one kind, and `Kitbash/Tools` holds all of it: the manifest and its
reader, the id and version rules, the repository list read out of the global config and
the open workspace's, the catalogue that decides what is offered, the installer, and the
scan of `<state>/tools/<id>/<version>/` that says what is here. A tool starts as its own
process, in its own folder, told which workspace is open. Installed and available are two
groups on the page and Install, Update, Update all, Check for updates and Uninstall all
work. **The global repository list is edited in the settings window**, on a Tool
repositories page, and a workspace's own list is still only ever read. **A tool no global
list offers is marked on its card**, and the mark names every workspace providing it.
**A tool a workspace provides is on the page in the workspaces providing it and nowhere
else**, installed or not, so switching workspaces moves the tools page the way it moves the
git and engine strips. An install records the repository it came from, in
`install.repository` and `install.global` in the tool's own state file, and `IProvidedTools`
is what applies the rule. A repository that has left every list keeps a tool the global list
installed and drops one a workspace installed. **An install that recorded nothing adopts the
repository answering for it**, so a tool installed before this existed scopes itself the next
time the workspace offering it is open, rather than staying everywhere forever. **Install from
folder is the other way in**, outside the seven steps: a folder holding a manifest is a
tool where it sits, under a `local.` id, and nothing is copied, so a build on this machine
runs from the folder it was built in and a rebuild needs no reinstall. Removing one
forgets the path and deletes nothing. **A tool being worked on declares almost nothing**:
`kitbash-tool.dev.json` names a command line such as `dotnet run` and takes the id, the name
and the version from the folder, and a folder holding one `.csproj` and no declaration at
all is read as that project. **A tool in a folder can name a `build`**, which the launcher runs and waits for under
a splash wearing the tool's mark before every launch, so a lone `.csproj` builds with
`dotnet build` and then runs with `--no-build`. Closing the splash cancels the build, and a
failed one raises a toast whose Show output opens the whole log. A command is refused in a downloaded manifest, since it runs a
program a payload does not carry, and allowed in a `kitbash-tool.json` sitting in a folder on
this machine, which is not marked as in development. **A tool in development is marked on its card**, the atom
in the warning tint, since it runs from a folder rather than from anything installed. **A
workspace can carry its own tools** in `.kitbash/tools/`, one folder each in any of those
same forms, under a `workspace.` id. They are installed in that workspace alone with nothing
to click, wear the workspace mark and cannot be removed from the page. **Step 7, the GitHub login, is what is left**, so a private repository cannot be
read and checking costs the unauthenticated allowance. `ITool`, `IToolActivation`,
`IToolRegistry` and the mock catalogue are gone, and Core keeps only
`SettingsScope.ForTool`. **No tool is published anywhere**, so nothing was measured
against a real Kitbash release. Read the plan before touching any of it.

**A workspace can take its engine from an engine repository**, such as a team's fork on
GitHub releases. `godot.repository` names one from `godot.repositories`, a pin without a
build owns a slot that replaces itself when a newer build lands, and export templates install
when asked. Measured against the live fork on Linux only. Read
`.claude/plans/engine-repositories.md` and the `kitbash-godot` skill before touching it.

**A tool can be a script, and the launcher waits for one.** `"kind": "script"` in the
manifest means the card says Run rather than Launch, the launcher runs the program in its
own folder and reads its output, and a modal reports what it writes. **A script reports in
either of two forms**, a prefixed plain line such as `@kitbash progress 40` or a JSON object
per line, and anything that is neither is a log line. **The manifest can also declare
`inputs`**, which draws a form before the run and turns the answers into the script's
arguments, with an input able to say it is remembered for next time. That is manifest format
2, and `.claude/plans/tool-scripts.md` has the contract and what could not be tested here.

**The node graph is built and it is the library's.** `ui:NodeGraph` is a canvas of nodes
joined by wires, from the `Node Graph Control` design, with `Rime`'s material graph as the
second use that decided the seam. **The library owns the canvas, the wires, the geometry and
the gestures, and an app owns what a node is**: a kind is a name mapped to an icon and a
colour, a port type is a name mapped to a colour, and nothing here evaluates a graph.
**Geometry is data rather than layout**, so a node's box comes from its port count and the
graph places, culls, fits and routes with no control realised. **Only what meets the viewport
is realised**, containers are pooled hidden in the tree, and the pan and the zoom ride on one
transform. **A node is drawn rather than composed**, one control instead of thirty, with every
run of text laid out once and kept, and `NodeTemplate` is the way to a body holding real
controls. **Zoomed far enough out nothing is realised at all** and the panel paints a box per
node. Measured over 2,000 nodes: 72 containers, 0.27ms a pan frame. Hit testing reads the
model rather than the tree, the way both grids do, and one hit test costs 1.9 microseconds
over 2,000 nodes. **The add node menu is the library's too**, `ui:NodePalette` over a
catalogue of `NodeChoice` the app supplies, opened by Tab, by a right click over nothing and
by a wire let go over nothing, and **a node it makes lands with its wired pin at the point the
wire was let go**. **Four ways out of it and all four are real**, since a menu a person cannot
see how to leave is a menu they close by picking something they did not want. **Every drag can
be taken back** with Escape or a lost capture. **A wire takes as many reroute points as a
person adds**, added on the length of wire that was double clicked rather than at the end. **A
node dropped across a wire goes into it and a Control drag cuts every wire it crosses**, which
is what every node editor offers for working on a graph rather than on one node, along with
align, spread, straighten and pick everything the selection reaches. **The arrows walk from
node to node and the canvas has automation peers**, so it can be read without a pointer. **A frame is a group and owns nothing**: it
resizes by any edge, renames by its tab, is made round the selection with Ctrl G, and carries
whatever has its middle inside it, so membership is where a thing is rather than anything
recorded and removing a frame leaves its contents. **One rename field serves a node, a frame
and a note**, over `GraphItem.Label`. **A node takes one of two shapes**: drawn, which is the
default and one control per node, or composed, which is `NodeTemplate` and `FooterTemplate`
over a body the app fills, with the card still drawing the frame, the header and the pins.
**The gallery has both**, THE NODE GRAPH over the value graph design and A MATERIAL GRAPH over
Rime's, and the second cooks a real texture per node, so rewiring anything changes what
everything downstream of it shows. **Three things are not built**: a tidy layout pass, a
colour picker for a frame, and undo, which is left to a tool over `GraphModel.Changed`. Read `.claude/plans/node-graph.md`
and the `kitbash-graphs` skill before touching any of it.

**The welcome window is built and it is the library's.** `ui:ProjectsWindow` is the window
an app opens with, from the `Projects Window` design, and it is the second whole window
`Kitbash.Ui` owns. **The library keeps the store and the app decides what a project is**:
`IRecentProjects` in Core holds paths, names, the order they were last opened in and whether
each is still there, and `IProjectKind` holds the words, the mark, the chip and what New,
Open and opening do. Search, sort, the row menu, the keyboard, locating a lost row and both
empty states are all real, and an app adds its own pages to the rail under the list.
**Nothing hosts it yet**, since no tool exists, so the gallery is where it runs, carrying
the design's three apps. `ui:Badge` gained a `tile` kind for the mark at the head of a row.
Read `.claude/plans/projects-window.md` before touching it.

**The splash window is built and it needs no theme.** `ui:SplashWindow` is the window an app
shows while it starts, from the `Splash Screen` design, and it is the third whole window
`Kitbash.Ui` owns. **It draws with no styles loaded at all**, which is verified headlessly by
clearing `Application.Styles` and rendering it: it supplies its own template, uses no
templated control, holds every colour as a literal and loads nothing from disk. The lozenge
lattice, the four corner brackets and the veil are geometry in `SplashBackdrop.Render` rather
than the SVG files they were transcribed from. The host gives it a mark, a name, a version and
a line, owns the lifecycle entirely, and **progress stays hidden until it calls `Report`**, so
a splash that never reports never runs a frame of animation. **The bar does both forms**, a
sweep when nothing says how far along the work is and a fill when something does. The whole
card drags the window, and it is not topmost. **It is the one window
`window.nativeChrome` does not reach**, since the desktop drawing a title bar over a splash
would repeat everything the card already says. **A person dismissing it before the app has a window
ends the app**, whatever the host had planned. **Both apps open behind one.** The gallery is
the worked example of the order a host uses, and **the launcher's update reports into it**, so
the update dialog is gone: the splash is up before the feed is asked, it carries the download
as a fraction, and a full bar is held before the update is applied. Read `.claude/plans/splash-window.md` before touching
it.

**The settings window is built and it is the launcher's.** Steps 1 to 5 of the six in
`.claude/plans/settings-schema.md` are done and only probes are left. `SettingsWindow` is in
`Kitbash.Ui` and draws whatever `SettingsSchema` it is handed, so a tool writes a schema
class and one line to open it. The launcher's schema is
`Kitbash/Settings/LauncherSettingsSchema`, its tree is Application, Workspace and State,
and the rail's cog opens it. The Workspace store lists every workspace by name with its own
settings under it, so any of them can be changed without switching to it first. Nothing has to be hand edited any more: every setting Core
declares is drawn, `workspaces.directory` included. A setting nothing rereads carries
`NeedsRestart`, and the footer grows a Save and restart button while one is waiting.

**A page can also hold an editor an app wrote itself.** `SettingsEditorRow` is the other
half of the readout row, for a value no descriptor can describe, and there are five. **Every
one of them that holds a list is a `ui:DataGrid`**, with a column per field, inline edit on a
double click, Escape to put a row back, and Add and Remove in the grid's own toolbar. A page
whose editor has something staged is not read again when the window comes back to the front,
which is what used to lose a row somebody had just added. It stages and saves with the rest of the page, so the unsaved
count and the Save button still mean what they say.

The design's red Reset Workbench button is deliberately not built. It deletes a person's
whole workspace list and nothing asked for it, so the State page reads the registry and
changes nothing.

The rail carries every state, including the two a pointer cannot reach on its own, an open
page under the cursor and an item that is open but disabled. All four are in the gallery.
The cog at its foot opens a window rather than a page, so it never stays selected.

## Open decisions

Do not assume any of these. Ask before building on one.

- Whether designer data moves to a custom format at all, and what that format is
- How the Godot side consumes it (EditorImportPlugin was the leading candidate,
  a runtime ResourceFormatLoader was the alternative)
- How references between data files are expressed (source file path was the
  leading candidate)
**Where a tool comes from is no longer one of these.** It is decided and written down in
`.claude/plans/tool-distribution.md`, and it is built apart from the GitHub login.

