using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>Invested levels on standard slots, or explicit skill entries from a source with its own selections.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "Kind")]
[JsonDerivedType(typeof(Levels), "Levels")]
[JsonDerivedType(typeof(Specified), "Exact")]
public abstract class CharacterSkills
{
	private CharacterSkills(IEnumerable<RawSkill>? free) => Free = Entries(free ?? []);
	private static IReadOnlyList<RawSkill> Entries(IEnumerable<RawSkill> entries)
	{
		ArgumentNullException.ThrowIfNull(entries);
		var copy = entries.ToArray();
		if (copy.Any(s => s is null)) throw new ArgumentException("Skill entries must be non-null.", nameof(entries));
		return Array.AsReadOnly(copy);
	}
	public IReadOnlyList<RawSkill> Free { get; }
	public static Levels All(int level, IEnumerable<RawSkill>? free = null) => new(level, null, null, free);
	public static Levels BySlot(int unionBurst, int[] main, int[] ex, IEnumerable<RawSkill>? free = null)
	{
		ArgumentNullException.ThrowIfNull(main); ArgumentNullException.ThrowIfNull(ex);
		return new(unionBurst, main, ex, free);
	}
	public static Specified Exact(IEnumerable<RawSkill> unionBurst, IEnumerable<RawSkill> main, IEnumerable<RawSkill> ex, IEnumerable<RawSkill>? free = null)
		=> new(unionBurst, main, ex, free);

	internal abstract (IReadOnlyList<RawSkill> Ub, IReadOnlyList<RawSkill> Main, IReadOnlyList<RawSkill> Ex) Resolve(BattleCharacter character, CharacterSkillCatalog catalog);

	/// <summary>Null Main and Ex apply the UnionBurst level to every defined standard slot.</summary>
	public sealed class Levels : CharacterSkills
	{
		public int UnionBurst { get; }
		public IReadOnlyList<int>? Main { get; }
		public IReadOnlyList<int>? Ex { get; }
		internal Levels(int ub, int[]? main, int[]? ex, IEnumerable<RawSkill>? free) : base(free)
		{
			ArgumentOutOfRangeException.ThrowIfNegative(ub);
			if (main?.Any(v => v < 0) == true || ex?.Any(v => v < 0) == true) throw new ArgumentException("Skill levels must be nonnegative.");
			UnionBurst = ub;
			Main = main is null ? null : Array.AsReadOnly(main.ToArray());
			Ex = ex is null ? null : Array.AsReadOnly(ex.ToArray());
		}
		[JsonConstructor]
		private Levels(int unionBurst, IReadOnlyList<int>? main = null, IReadOnlyList<int>? ex = null, IReadOnlyList<RawSkill>? free = null)
			: this(unionBurst, main?.ToArray(), ex?.ToArray(), (IEnumerable<RawSkill>?)free) { }
		internal override (IReadOnlyList<RawSkill>, IReadOnlyList<RawSkill>, IReadOnlyList<RawSkill>) Resolve(BattleCharacter character, CharacterSkillCatalog catalog)
			=> catalog.Resolve(character, this);
	}

	public sealed class Specified : CharacterSkills
	{
		public IReadOnlyList<RawSkill> UnionBurst { get; }
		public IReadOnlyList<RawSkill> Main { get; }
		public IReadOnlyList<RawSkill> Ex { get; }
		internal Specified(IEnumerable<RawSkill> ub, IEnumerable<RawSkill> main, IEnumerable<RawSkill> ex, IEnumerable<RawSkill>? free) : base(free)
		{
			UnionBurst = Entries(ub); Main = Entries(main); Ex = Entries(ex);
		}
		[JsonConstructor]
		private Specified(IReadOnlyList<RawSkill> unionBurst, IReadOnlyList<RawSkill> main, IReadOnlyList<RawSkill> ex, IReadOnlyList<RawSkill>? free = null)
			: this((IEnumerable<RawSkill>)unionBurst, main, ex, free) { }
		internal override (IReadOnlyList<RawSkill>, IReadOnlyList<RawSkill>, IReadOnlyList<RawSkill>) Resolve(BattleCharacter character, CharacterSkillCatalog catalog)
			=> (UnionBurst, Main, Ex);
	}
}
