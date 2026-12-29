namespace Kitbash.Core.Godot;

/// <summary>The C# compiler process dotnet leaves running between builds.</summary>
public interface ICompilerServer
{
    /// <summary>
    /// Asks the compiler that builds this folder to stay running for this long without a
    /// build. A server never takes a shorter time than it already has. Never throws, since a build that finished is good whether or not this worked.
    /// </summary>
    Task KeepWarmAsync(string directory, TimeSpan idle, CancellationToken cancellationToken);
}
