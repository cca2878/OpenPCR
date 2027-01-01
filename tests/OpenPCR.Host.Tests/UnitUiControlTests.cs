using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Elements;
using Elements.Battle;
using Elements.Battle.Core;
using Elements.Data;
using OpenPCR;
using OpenPCR.Runtime.Api;
using OpenPCR.Runtime.Impl;
using OpenPCR.UICompat;

internal static class UnitUiControlTests
{
	public class BattleProbe : DispatchProxy
	{
		internal readonly List<UnitCtrl> Enemies = [];
		internal bool GuestCutin;
		internal bool TalentEffect;
		internal bool Quadruple;
		internal int BlockingAnimation;
		internal Action? Skip;
		protected override object? Invoke(MethodInfo? method, object?[]? args)
		{
			switch (method?.Name)
			{
				case "get_CanQuadruple": return Quadruple;
				case "get_IsGuestCutinPlaying": return GuestCutin;
				case "get_IsTalentBonusEffectPlaying": return TalentEffect;
				case "get_EnemyList": return Enemies;
				case "get_IsPrincessSkillMovieRunning": return BlockingAnimation == 1;
				case "GetIsPlayCutin": return BlockingAnimation == 2;
				case "get_IsPlayingNoCutInMotionForPSkill": return BlockingAnimation == 3;
				case "get_IsPlayingNoCutInMotion": return BlockingAnimation == 4;
				case "ExecuteSkipProcess": Skip = (Action)args![0]!; return null;
				default: throw new InvalidOperationException(method?.Name);
			}
		}
	}

	private sealed class Scale : IBattleTimeScaleForUnitUiCtrl
	{
		public List<string> Writes = [];
		public bool SpeedupFlag { get => throw new InvalidOperationException(); set => Writes.Add("speed " + value); }
		public bool IsSpeedQuadruple { get => throw new InvalidOperationException(); set => Writes.Add("quad " + value); }
	}

	private static T Shell<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

	public static void Run(Action<bool, string> check)
	{
		var ui = new UnitUiCtrl();
		var manager = DispatchProxy.Create<IBattleManagerForUnitUiCtrl, BattleProbe>();
		var battle = (BattleProbe)manager;
		RuntimeBinding.Set(ui, "battleManager", manager);
		var scale = new Scale();
		RuntimeBinding.Set(ui, "battleTimeScale", scale);
		var settings = Shell<SaveDataManager>();
		RuntimeBinding.Set(ui, "saveDataManager", settings);
		PreparedSettingsInputs.Bind(settings, new Dictionary<string, object>
		{
			[nameof(settings.AutoSpeedSetting)] = new AutoSpeedSetting { IsAuto = true, IsAllSet = true },
			[nameof(settings.IsBattleSpeedQuadruple)] = true
		});
		try
		{
			RuntimeBinding.Call(ui, "setSpeedModeSettings", true, false);
			check(string.Join(",", scale.Writes) == "quad False,speed True", "Quadruple must be set before enabling speed.");
			RuntimeBinding.Call(ui, "setSpeedModeSettingsBackup");
			RuntimeBinding.Call(ui, "saveSpeedSetting");
			check(settings.AutoSpeedSetting.IsSpeedUp && settings.AutoSpeedSetting.IsAuto && settings.AutoSpeedSetting.IsAllSet &&
				settings.IsBattleSpeedQuadruple, "A mode without 4x speed overwrote unrelated settings.");
			RuntimeBinding.Call(ui, "setSpeedModeSettings", false, false);
			RuntimeBinding.Call(ui, "saveSpeedSetting");
			check(!settings.AutoSpeedSetting.IsSpeedUp && !settings.IsBattleSpeedQuadruple &&
				(bool)RuntimeBinding.Get(ui, "speedModeFlagBackup")!, "Disabling fast-forward did not clear 4x or changed the backup.");
			battle.Quadruple = true;
			RuntimeBinding.Call(ui, "setSpeedModeSettings", true, true);
			RuntimeBinding.Call(ui, "saveSpeedSetting");
			check(settings.IsBattleSpeedQuadruple && PreparedSettingsInputs.SaveCount(settings) == 0, "4x speed was not restored independently of explicit saves.");
		}
		finally { PreparedSettingsInputs.Release(settings); }

		var player = Shell<UnitCtrl>();
		var enemy = Shell<UnitCtrl>();
		RuntimeBinding.Set(player, "ComponentUnionBurst", Shell<UnitComponentUnionBurst>());
		RuntimeBinding.Set(enemy, "ComponentUnionBurst", Shell<UnitComponentUnionBurst>());
		RuntimeBinding.Set(ui, "UnitCtrls", new[] { player });
		battle.Enemies.Add(enemy);
		battle.GuestCutin = true;
		RuntimeBinding.Call(ui, "performTapPanelAction", 0, true, false);
		battle.GuestCutin = false;
		battle.TalentEffect = true;
		RuntimeBinding.Call(ui, "performTapPanelAction", 0, false, true);
		check(!player.ComponentUnionBurst.IsUbExecTrying && !enemy.ComponentUnionBurst.IsUbExecTrying, "A cut-in or bonus effect admitted an early tap.");
		battle.TalentEffect = false;
		RuntimeBinding.Call(ui, "performTapPanelAction", 0, false, true);
		check(!player.ComponentUnionBurst.IsUbExecTrying && enemy.ComponentUnionBurst.IsUbExecTrying, "Enemy tap reached the wrong UB component.");
		RuntimeBinding.Call(ui, "performTapPanelAction", 0, true, false);
		check(player.ComponentUnionBurst.IsUbExecTrying, "Manual player tap failed.");
		RuntimeBinding.Call(ui, "turnSkillReadyGuest", true);
		ui.SetDispGuestSkillReserve(true);
		check(ui.ReservedGuestSkill && (bool)RuntimeBinding.Get(ui, "guestSkillReady")!, "Guest reservation lost readiness without a renderer.");
		ui.SetDispGuestSkillReserve(false);
		check(!ui.ReservedGuestSkill, "Guest reservation did not clear.");
		RuntimeBinding.Set(ui, "selectedSkillId", 99);
		ui.HidePopUp();
		check((int)RuntimeBinding.Get(ui, "selectedSkillId")! == 0, "Popup close left the previous skill selected.");
		RuntimeBinding.Call(ui, "setConnectRankFrame", 0, 0, 0);
		bool rejected = false;
		try { RuntimeBinding.Call(ui, "setConnectRankFrame", 0, 1, 1); }
		catch (OutOfBoundaryException) { rejected = true; }
		check(rejected, "Connect Rank frame lookup unexpectedly passed.");

		var prior = Singleton<TempData>.Instance;
		var temp = Shell<TempData>();
		RuntimeBinding.Instance(typeof(Singleton<>), typeof(TempData), temp);
		try
		{
			ui.EnableTap = false;
			RuntimeBinding.Call(ui, "onClickSkipBattleButton");
			check(battle.Skip is null, "Disabled tap requested a battle skip.");
			ui.EnableTap = true;
			RuntimeBinding.Call(ui, "onClickSkipBattleButton");
			check(battle.Skip is not null && temp.BattleSkipState == eBattleSkipState.NOT_SKIPPING, "A skip request did not wait for its callback.");
			temp.BattleSkipState = eBattleSkipState.PREPARING_TO_SKIP;
			var waiting = (IEnumerator)RuntimeBinding.Call(ui, "startSkipping")!;
			for (int i = 1; i <= 4; i++)
			{
				battle.BlockingAnimation = i;
				check(waiting.MoveNext() && temp.BattleSkipState == eBattleSkipState.PREPARING_TO_SKIP, "Battle skip ignored an active UB animation.");
			}
			battle.BlockingAnimation = 0;
			check(!waiting.MoveNext() && temp.BattleSkipState == eBattleSkipState.SKIPPING, "Battle skip did not start after the last animation.");
		}
		finally { RuntimeBinding.Instance(typeof(Singleton<>), typeof(TempData), prior); }

		var button = new CustomUIButton();
		var root = Shell<GameObject>();
		RuntimeBinding.Set(ui, "allSetModeButton", button);
		RuntimeBinding.Set(ui, "buttonLayoutGrid", Shell<UIGrid>());
		EngineSceneActivity State(bool visible) => new(root, visible, false, byte.MaxValue, [new(button, true)]);
		SceneScripting.Initialize([new(new(root, (IntPtr)1), [new(Shell<Transform>(), (IntPtr)2), new(button, (IntPtr)3)], null, State(true))]);
		try
		{
			PreparedSceneOperations.Initialize(_ => throw new InvalidOperationException(), (_, value) => SceneScripting.PublishActivity([State(value)]));
			RuntimeBinding.Call(ui, "hideAllSetButton");
			check(!button.gameObject.activeSelf, "Hidden SET control could still restore an automatic reservation.");
			root.SetActive(true);
			ui.HideSettingButtons();
			check(!button.gameObject.activeSelf, "Settings hide failed to disable the prepared button.");
		}
		finally
		{
			PreparedSceneOperations.EndSession();
			SceneScripting.EndSession();
		}
	}
}
