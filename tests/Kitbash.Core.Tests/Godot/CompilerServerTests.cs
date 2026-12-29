using Kitbash.Core.Godot;
using Kitbash.Core.IO;
using Kitbash.Core.Platform;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kitbash.Core.Tests.Godot;

/// <summary>Asking the compiler to stay running, over scripted dotnet answers.</summary>
public sealed class CompilerServerTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "kitbash compiler " + Guid.NewGuid().ToString("n"));
    private readonly ScriptedDotnet _dotnet = new();
    private readonly FakeTools _tools = new();
    private readonly ServiceProvider _provider;

    public CompilerServerTests()
    {
        var services = new ServiceCollection();
        services.TryAddSingleton<IUserDirectories>(new TestDirectories(_root));
        services.TryAddSingleton<IProcessRunner>(_dotnet);
        services.TryAddSingleton<IExternalTools>(_tools);

        _provider = services.AddKitbashEngines().BuildServiceProvider();
        _dotnet.Sdks = $"9.0.123 [{Sdks}]{Environment.NewLine}10.0.1 [{Sdks}]{Environment.NewLine}10.0.116 [{Sdks}]{Environment.NewLine}";
    }

    private string Sdks => Path.Combine(_root, "sdk");

    public void Dispose()
    {
        _provider.Dispose();

        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public async Task TheCompilerOfTheSdkTheFolderUsesIsAskedToStay()
    {
        Compiler("10.0.1");
        var compiler = Compiler("10.0.116");
        _dotnet.Version = "10.0.116" + Environment.NewLine;

        await KeepWarm();

        Assert.All(_dotnet.Asked, request => Assert.Equal(_root, request.WorkingDirectory));
        Assert.Equal([compiler, "/shared", "/keepalive:1800", "/version"], _dotnet.Asked[^1].Arguments);
    }

    [Fact]
    public async Task NoDotnetAsksNothing()
    {
        _tools.Path = null;

        await KeepWarm();

        Assert.Empty(_dotnet.Asked);
    }

    [Fact]
    public async Task AnSdkWithNoCompilerIsLeftAlone()
    {
        _dotnet.Version = "10.0.116";

        await KeepWarm();

        Assert.DoesNotContain(_dotnet.Asked, request => request.Arguments.Contains("/shared"));
    }

    [Fact]
    public async Task AFailureIsSwallowed()
    {
        _dotnet.Fails = true;

        await KeepWarm();

        Assert.Single(_dotnet.Asked);
    }

    private Task KeepWarm() =>
        _provider.GetRequiredService<ICompilerServer>().KeepWarmAsync(_root, TimeSpan.FromMinutes(30), CancellationToken.None);

    private string Compiler(string version)
    {
        var directory = Path.Combine(Sdks, version, "Roslyn", "bincore");
        var file = Path.Combine(directory, "csc.dll");

        Directory.CreateDirectory(directory);
        File.WriteAllText(file, string.Empty);

        return file;
    }

    private sealed class ScriptedDotnet : IProcessRunner
    {
        public List<ProcessRequest> Asked { get; } = [];

        public string Version { get; set; } = string.Empty;

        public string Sdks { get; set; } = string.Empty;

        public bool Fails { get; set; }

        public void Run(ProcessRequest request) => throw new NotSupportedException();

        public Task<ProcessOutput> ReadAsync(ProcessRequest request, CancellationToken cancellation = default)
        {
            Asked.Add(request);

            if (Fails)
            {
                throw new OperationCanceledException();
            }

            var output = request.Arguments[0] switch
            {
                "--version" => Version,
                "--list-sdks" => Sdks,
                _ => string.Empty,
            };

            return Task.FromResult(new ProcessOutput(0, output, string.Empty));
        }

        public Task<ProcessOutput> ReadLinesAsync(
            ProcessRequest request, Action<string> onLine, CancellationToken cancellation = default) =>
            throw new NotSupportedException();
    }

    private sealed class FakeTools : IExternalTools
    {
        public string? Path { get; set; } = "dotnet";

        public ExternalTool Git => new("git", null, null, ConfiguredIsMissing: false);

        public ExternalTool Dotnet => new("dotnet", Path, null, ConfiguredIsMissing: false);
    }

    private sealed class TestDirectories(string root) : IUserDirectories
    {
        public string ConfigurationFor(string application) => Path.Combine(root, "config");

        public string StateFor(string application) => Path.Combine(root, "state", application);

        public string CacheFor(string application) => Path.Combine(root, "cache");

        public string RuntimeFor(string application) => Path.Combine(root, "run");
    }
}
