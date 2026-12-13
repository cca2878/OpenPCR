using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>
/// A character's skills as identities, levels and slot numbers: one Union Burst, the main skills and EX skills in slot
/// order, and any free skills. <see cref="SkillLevels"/> derives these entries from levels during declaration.
/// </summary>
public sealed class CharacterSkills
{
	public IReadOnlyList<RawSkill> UnionBurst { get; }
	public IReadOnlyList<RawSkill> Main { get; }
	public IReadOnlyList<RawSkill> Ex { get; }
	public IReadOnlyList<RawSkill> Free { get; init; } = Array.Empty<RawSkill>();

	[JsonConstructor]
	public CharacterSkills(IReadOnlyList<RawSkill> unionBurst, IReadOnlyList<RawSkill> main, IReadOnlyList<RawSkill> ex)
	{
		UnionBurst = Entries(unionBurst, nameof(unionBurst)); Main = Entries(main, nameof(main)); Ex = Entries(ex, nameof(ex));
	}

	internal void Validate()
	{
		if (Free is null || Free.Any(s => s is null)) throw new ArgumentException("Skill entries must be non-null.");
	}

	private static IReadOnlyList<RawSkill> Entries(IReadOnlyList<RawSkill> entries, string name)
	{
		ArgumentNullException.ThrowIfNull(entries, name);
		var copy = entries.ToArray();
		if (copy.Any(s => s is null)) throw new ArgumentException("Skill entries must be non-null.", name);
		return Array.AsReadOnly(copy);
	}
}
