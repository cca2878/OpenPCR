using System;
using System.Linq;
using System.Reflection;

namespace OpenPCR.Host;

/// <summary>
/// Informational version of the loaded OpenPCR build and the game target it reproduces, such as <c>cn/11.7.2</c>.
/// </summary>
public sealed record EngineBuild(string Version, string GameTarget)
{
	/// <summary>Read from the assembly attributes on each call; no static state, so checkpoints are unaffected.</summary>
	public static EngineBuild Current => Read(typeof(EngineBuild).Assembly);

	public override string ToString() => "OpenPCR " + Version + " (" + GameTarget + ")";

	private static EngineBuild Read(Assembly assembly)
	{
		string? version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
		string? target = assembly.GetCustomAttributes<AssemblyMetadataAttribute>().SingleOrDefault(a => a.Key == "OpenPCR.GameTarget")?.Value;
		if (string.IsNullOrEmpty(version) || string.IsNullOrEmpty(target))
			throw new InvalidOperationException("OpenPCR.Host was built without its version or game target.");
		return new(version, target);
	}
}
