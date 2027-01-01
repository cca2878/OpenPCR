using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Elements;
using OpenPCR;

internal static class SpeedSettingsTests
{
	internal static void Run(Action<bool, string> check)
	{
		var owner = (SaveDataManager)RuntimeHelpers.GetUninitializedObject(typeof(SaveDataManager));
		void Reject(string message)
		{
			bool rejected = false;
			try { owner.IsBattleSpeedQuadruple = true; }
			catch (InvalidOperationException) { rejected = true; }
			check(rejected, message);
		}
		Reject("Unbound speed preference write was accepted.");
		PreparedSettingsInputs.Bind(owner, new Dictionary<string, object>());
		Reject("Missing speed preference gained a default on write.");
		PreparedSettingsInputs.Release(owner);
		PreparedSettingsInputs.Bind(owner, new Dictionary<string, object> { [nameof(SaveDataManager.IsBattleSpeedQuadruple)] = 1 });
		Reject("Wrong speed preference type was accepted.");
		PreparedSettingsInputs.Release(owner);
		PreparedSettingsInputs.Bind(owner, new Dictionary<string, object> { [nameof(SaveDataManager.IsBattleSpeedQuadruple)] = false });
		owner.IsBattleSpeedQuadruple = true;
		check(owner.IsBattleSpeedQuadruple, "Native speed preference write was not visible to its next read.");
		owner.IsBattleSpeedQuadruple = false;
		check(!owner.IsBattleSpeedQuadruple, "Native speed preference could not be cleared.");
		check(PreparedSettingsInputs.SaveCount(owner) == 0, "Speed preference setter added an explicit save absent from Native.");
		PreparedSettingsInputs.Release(owner);
		Reject("Released speed preference owner remained writable.");

		PreparedSettingsInputs.Bind(owner, new Dictionary<string, object>
		{
			[nameof(SaveDataManager.UseUbSetMode)] = false,
			[nameof(SaveDataManager.BattlePlayUbEffect)] = 1,
			[nameof(SaveDataManager.BattlePlayUbEffectClanBattle)] = 0,
			[nameof(SaveDataManager.TrialBattleInfinityHpActiveQuestIds)] = new List<int>()
		});
		try
		{
			owner.UseUbSetMode = true;
			check(owner.UseUbSetMode, "UB reservation write did not reach the bound settings.");
			check(owner.BattlePlayUbEffect == 1 && owner.BattlePlayUbEffectClanBattle == 0, "UB preferences were conflated.");
			owner.BattlePlayUbEffectClanBattle = 1;
			owner.BattlePlayUbEffect = 0;
			check(owner.BattlePlayUbEffect == 0 && owner.BattlePlayUbEffectClanBattle == 1, "A UB preference write affected the other mode.");
			var quests = new List<int> { 9 };
			owner.TrialBattleInfinityHpActiveQuestIds = quests;
			quests.Clear();
			owner.TrialBattleInfinityHpActiveQuestIds.Clear();
			check(owner.TrialBattleInfinityHpActiveQuestIds is [9], "Saved quest IDs shared the caller's mutable list.");
			check(PreparedSettingsInputs.SaveCount(owner) == 0, "Setting writes must not dispatch an extra save.");
		}
		finally { PreparedSettingsInputs.Release(owner); }
	}
}
