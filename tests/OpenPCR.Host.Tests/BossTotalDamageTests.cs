using System;
using System.Collections;
using System.Runtime.CompilerServices;
using Elements;
using Elements.Battle;
using OpenPCR;
using OpenPCR.Host;
using OpenPCR.Runtime.Api;
using OpenPCR.Runtime.Impl;

internal static class BossTotalDamageTests
{
	internal static void Run(Action<bool, string> check)
	{
		var header = new PartsBossTotalDamage();
		var pools = (IDictionary)RuntimeBinding.Get(header, "particlePool")!;
		IList Pool(string name) => (IList)pools[Enum.Parse(pools.GetType().GenericTypeArguments[0], name)]!;
		var combo = Pool("COMBO");
		var path = Pool("PATH");
		var large = Pool("LARGE");
		static bool InUse(IList pool, int i) => (bool)RuntimeBinding.Get(pool[i]!, "InUse")!;
		long Damage() => (long)RuntimeBinding.Get(header, "currentDamage")!;
		var root = (GameObject)RuntimeHelpers.GetUninitializedObject(typeof(GameObject));
		var transform = (Transform)RuntimeHelpers.GetUninitializedObject(typeof(Transform));
		EngineSceneActivity Active(bool enabled) => new(root, enabled, false, byte.MaxValue, [new(header, true)]);
		var previous = ScriptingRandom.Peek();
		var observer = ScriptingRandom.Observer;
		SceneScripting.Initialize([new(new(root, (IntPtr)1), [new(transform, (IntPtr)2), new(header, (IntPtr)3)], null, Active(false))]);
		try
		{
			using var driver = new PreparedCoroutineDriver();
			ScriptingTime.Initialize(default, 1f);
			int frame = 0;
			void Advance(int ticks = 1)
			{
				ScriptingTime.PublishUpdate(new(default, new(ticks, 8, 1), default, default, ++frame));
				driver.BeginFrame(frame);
				driver.Update();
				driver.EndFrame();
			}
			header.Init(7, false);
			header.SetDamageNormal(8);
			header.SetDamageUB(9, eDamageEffectType.COMBO);
			check(Damage() == 7 && combo.Count == 0, "An inactive header changed the amount or started a particle.");
			SceneScripting.PublishActivity([Active(true)]);
			header.SetDamageNormal(10);
			check(Damage() == 10, "Normal damage did not update the header immediately.");
			header.SetDamageUB(11, eDamageEffectType.NORMAL);
			header.SetDamageUB(12, eDamageEffectType.INVALID_VALUE);
			check(Damage() == 11, "Normal UB damage or the unknown effect case changed.");
			header.SetDamageUB(13, eDamageEffectType.COMBO);
			header.SetDamageUB(14, eDamageEffectType.COMBO);
			check(Damage() == 14 && combo.Count == 2 && InUse(combo, 0) && InUse(combo, 1), "Overlapping combos reused an occupied particle.");

			ScriptingRandom.SetSeed(703);
			var before = ScriptingRandom.Peek();
			float sample = ScriptingRandom.RangeFloat(-2f, 2f);
			ScriptingRandom.Current = before;
			check(BattleManager.HeldRandom(-2f, 2f) == sample && before.Equals(ScriptingRandom.Peek()), "Held float draw did not restore the RNG.");
			int touches = 0;
			ScriptingRandom.Observer = () => touches++;
			header.SetDamageUB(18, eDamageEffectType.LARGE);
			Advance();
			Advance(0);
			check(Damage() == 14 && path.Count == 0 && touches == 0, "Large damage advanced during the lead-in or a zero delta frame.");
			header.SetDamageNormal(25);
			Advance();
			check(Damage() == 25 && path.Count == 1 && InUse(path, 0), "Delayed large damage rolled back a newer value or failed to start its path.");
			check(touches == 3 && before.Equals(ScriptingRandom.Peek()), "A path must perform one saved draw, then restore the original RNG state.");
			Advance();
			Advance();
			check(!InUse(combo, 0) && !InUse(combo, 1) && InUse(path, 0) && large.Count == 0, "Combo and path clocks must expire separately.");
			header.SetDamageUB(27, eDamageEffectType.COMBO);
			check(combo.Count == 2 && InUse(combo, 0) && !InUse(combo, 1), "The first available combo particle was not reused.");
			Advance();
			check(!InUse(path, 0) && large.Count == 1 && InUse(large, 0), "Path completion must hand off to the large effect.");
			Advance(3);
			check(!InUse(combo, 0) && InUse(large, 0), "The large particle ended early.");
			Advance();
			check(!InUse(large, 0) && touches == 3, "The large particle did not expire at half a second or used extra RNG.");
		}
		finally
		{
			ScriptingTime.EndSession();
			SceneScripting.EndSession();
			ScriptingRandom.Observer = observer;
			ScriptingRandom.Current = previous;
		}
	}
}
