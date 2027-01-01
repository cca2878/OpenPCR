using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Elements;
using Elements.Battle.Core;
using Elements.Data;
using Microsoft.Data.Sqlite;
using OpenPCR;
using OpenPCR.BattleInputs;
using OpenPCR.Host;

internal static class SkillInputTests
{
	internal static void Run(Action<bool, string> check)
	{
		void Reject(Action action, string expected)
		{
			try { action(); check(false, "Accepted " + expected); }
			catch (OutOfBoundaryException error) { check(error.Member.Contains(expected, StringComparison.Ordinal), error.Message); }
		}

		using var db = new SqliteConnection("Data Source=:memory:");
		db.Open();
		using var cmd = db.CreateCommand();
		var fields = Enumerable.Range(1, 20).Reverse().Select(i => $"depend_action_{i} INTEGER DEFAULT 0, action_{i} INTEGER DEFAULT 0");
		cmd.CommandText = $"""
			CREATE TABLE skill_data(skill_id INTEGER PRIMARY KEY, skill_cast_time REAL DEFAULT 0, {string.Join(", ", fields)});
			INSERT INTO skill_data(skill_id, action_10, depend_action_10) VALUES(1, 100, 72);
			INSERT INTO skill_data(skill_id, depend_action_20) VALUES(8, 91);
			INSERT INTO skill_data(skill_id, action_11) VALUES(2, 101);
			INSERT INTO skill_data(skill_id, action_20) VALUES(3, 102);
			INSERT INTO skill_data(skill_id, action_1) VALUES(4, 103), (5, 104), (6, 105), (7, 106), (9, 106);
			CREATE TABLE skill_action(action_id INTEGER PRIMARY KEY, action_type INTEGER, action_detail_1 INTEGER, action_value_3 REAL);
			INSERT INTO skill_action VALUES(100,1,15,210), (103,98,1,0), (104,1,0,0), (105,134,0,0), (106,1,0,0);
			CREATE TABLE labyrinth_skill_action_replace AS SELECT * FROM skill_action WHERE 0;
			INSERT INTO labyrinth_skill_action_replace VALUES(104,9,12,0), (105,1,0,0);
			CREATE TABLE unit_skill_data(unit_id, main_skill_revolution_1 DEFAULT 0, main_skill_revolution_2 DEFAULT 0,
				sp_skill_revolution_1 DEFAULT 0, sp_skill_revolution_2 DEFAULT 0, sp_skill_1 DEFAULT 0, sp_skill_2 DEFAULT 0,
				sp_skill_3 DEFAULT 0, sp_skill_4 DEFAULT 0, sp_skill_5 DEFAULT 0, sp_skill_evolution_1 DEFAULT 0,
				sp_skill_evolution_2 DEFAULT 0, sp_union_burst DEFAULT 0, union_burst DEFAULT 0, union_burst_evolution DEFAULT 0,
				main_skill_evolution_1 DEFAULT 0, main_skill_evolution_2 DEFAULT 0,
				{string.Join(", ", Enumerable.Range(1, 10).Select(i => $"main_skill_{i} DEFAULT 0"))});
			INSERT INTO unit_skill_data(unit_id, main_skill_revolution_1) VALUES(10, 7);
			INSERT INTO unit_skill_data(unit_id, sp_skill_1) VALUES(11, 2);
			INSERT INTO unit_skill_data(unit_id, sp_skill_1, main_skill_3) VALUES(12, 3, 7);
			INSERT INTO unit_skill_data(unit_id, sp_skill_2) VALUES(13, 2);
			INSERT INTO unit_skill_data(unit_id, main_skill_revolution_2) VALUES(14, 9);
			CREATE TABLE unit_skill_data_rf(skill_id, rf_skill_id, min_lv);
			INSERT INTO unit_skill_data_rf VALUES(1, 3, 10), (5, 9, 2);
			CREATE TABLE enemy_ignore_skill_rf(enemy_id);
			CREATE TABLE spskill_lv_initialize_data(initialize_skill_id, base_skill_id);
			INSERT INTO spskill_lv_initialize_data VALUES(3, 7);
			CREATE TABLE ex_equipment_data(ex_equipment_id, passive_skill_id_1, passive_skill_id_2);
			INSERT INTO ex_equipment_data VALUES(80, 5, 0), (81, 0, 3);
			""";
		cmd.ExecuteNonQuery();
		var read = new MasterInputs(db);
		var master = new SkillInputChecks(db);
		var first = read.Skill(1);
		check(first.ActionIds.Count == 20 && first.DependedIds.Count == 20 && first.ActionIds[9] == 100 &&
			first.DependedIds[9] == 72 && first.DependedIds[19] == 0, "Action and dependency slots must be resolved by column name.");
		Reject(() => read.Skill(2), "action_11=101");
		Reject(() => read.Skill(3), "action_20=102");
		Reject(() => read.Skill(8), "depend_action_20=91");
		Reject(() => read.Action(103), "ENERGY_DAMAGE_REDUCE_LIMIT");
		master.RequireSkill(5, false);
		master.RequireSkill(6, true);
		Reject(() => master.RequireSkill(5, true), "STACKABLE_SLIP");
		Reject(() => master.RequireSkill(6, false), "FOLLOW_UP_DAMAGE");
		var unit = new UnitData();
		unit.SetUnitLevel(1);
		SkillLevelInfo Level(int id, int level)
		{
			var skill = new SkillLevelInfo(); skill.SetSkillId(id); skill.SetSkillLevel(level); return skill;
		}
		unit.SetMainSkill([Level(1, 9), Level(4, 0)]);
		master.RequireUnitSkills(unit, 10, false);
		Reject(() => master.RequireUnitSkills(unit, 11, false), "action_11=101");
		unit.MainSkill[1].SetSkillLevel(1);
		Reject(() => master.RequireUnitSkills(unit, 10, false), "ENERGY_DAMAGE_REDUCE_LIMIT");
		unit.SetMainSkill([Level(1, 10)]);
		Reject(() => master.RequireUnitSkills(unit, 10, false), "action_20=102");
		unit.SetMainSkill([Level(7, 10)]);
		Reject(() => master.RequireUnitSkills(unit, 10, false), "REVOLUTION");
		Reject(() => master.RequireUnitSkills(unit, 12, false), "action_20=102");
		master.RequireUnitSkills(unit, 13, false);
		unit.MainSkill[0].SetSkillLevel(0);
		master.RequireUnitSkills(unit, 12, false);
		unit.SetMainSkill([Level(5, 2)]);
		Reject(() => master.RequireUnitSkills(unit, 14, false), "REVOLUTION");

		var account = new PreparedAccountGrowth([new PreparedExtraEquipmentIdentity(111, 81)]);
		var slot = new ExtraEquipSlot();
		RuntimeBinding.Set(slot, "ExEquipmentId", 80);
		unit.SetExEquipSlot([slot]);
		master.RequireEquipmentSkills(unit, account, false);
		Reject(() => master.RequireEquipmentSkills(unit, account, true), "STACKABLE_SLIP");
		RuntimeBinding.Set(slot, "SerialId", 111);
		Reject(() => master.RequireEquipmentSkills(unit, account, false), "action_20=102");

		void Action(eActionType type, int detail, double value = 0) => SkillInputValidation.RequireAction(99, (int)type, detail, value);
		Reject(() => Action(eActionType.KNOCK, 5), "parabolic knock");
		Action(eActionType.KNOCK, 4);
		Reject(() => Action(eActionType.TRIGER, 15), "SLIP_DAMAGE_FOR_ENEMY");
		Reject(() => Action(eActionType.SILENCE, 2), "BERSERK");
		Reject(() => Action(eActionType.SLIP_DAMAGE, (int)eSlipDamageType.STACKABLE_SLIP), "STACKABLE_SLIP");
		foreach (var type in new[] { eActionType.IF_FOR_ALL, eActionType.IF_FOR_CHILDREN })
		{
			Reject(() => Action(type, (int)eIfType.BARRIER_COUNT), "barrier IfType");
			Reject(() => Action(type, (int)eIfType.BARRIER_BOTH_DRAIN), "barrier IfType");
			Reject(() => Action(type, (int)eIfType.BUFF_DEBUFF, 210), "DEBUFF_ENHANCE");
			Action(type, (int)eIfType.BARRIER, 210);
		}
		foreach (var type in new[] { eActionType.BUFF_DEBUFF, eActionType.CHANGE_PARAMETER_FIELD, eActionType.LOOP_MOTION_BUFF_DEBUFF, eActionType.SEAL_BUFF_DEBUFF })
		{
			Reject(() => Action(type, (int)BuffParamKind.DEBUFF_ENHANCE), "DEBUFF_ENHANCE");
			Action(type, (int)BuffParamKind.BUFF_ENHANCE);
		}
		Reject(() => BuffDebuffAction.GetChangeParamKind(210), "DEBUFF_ENHANCE");
		check((int)BuffDebuffAction.GetChangeParamKind(211) == 21, "Only 210 takes the DEBUFF_ENHANCE branch.");
		Reject(() => Action(eActionType.IF_FOR_ALL, (int)eIfType.BUFF_DEBUFF, Math.BitDecrement(210)), "DEBUFF_ENHANCE");
		Action(eActionType.IF_FOR_CHILDREN, (int)eIfType.BUFF_DEBUFF, Math.BitDecrement(210));
		Action(eActionType.ATTACK, 750);
		Action(eActionType.SUMMON, 15);
		Action(eActionType.ENCHANT_TRIGGER, 15);
		Action(eActionType.SILENCE, 1);
		Action(eActionType.ENERGY_DAMAGE_REDUCE, 0);
		Action(eActionType.TRANSCEND_DAMAGE, 210);
		Mirror(check);
	}

	private static void Mirror(Action<bool, string> check)
	{
		var old = ManagerSingleton<MasterDataManager>.Instance;
		var manager = (MasterDataManager)RuntimeHelpers.GetUninitializedObject(typeof(MasterDataManager));
		var action = new MasterSkillAction.SkillAction(action_id: 88);
		var replacement = new MasterLabyrinthSkillActionReplace.LabyrinthSkillActionReplace(action_id: 88);
		var actions = new MasterSkillAction(null);
		var replacements = new MasterLabyrinthSkillActionReplace(null);
		RuntimeBinding.Set(actions, "_lazyPrimaryKeyDictionary", new Dictionary<int, MasterSkillAction.SkillAction> { [88] = action });
		RuntimeBinding.Set(replacements, "_lazyPrimaryKeyDictionary", new Dictionary<int, MasterLabyrinthSkillActionReplace.LabyrinthSkillActionReplace> { [88] = replacement });
		RuntimeBinding.Set(manager, "masterSkillAction", actions);
		RuntimeBinding.Set(manager, "masterLabyrinthSkillActionReplace", replacements);
		RuntimeBinding.Instance(typeof(ManagerSingleton<>), typeof(MasterDataManager), manager);
		try
		{
			var skill = new MasterSkillData.SkillData(action_11: 77, depend_action_11: 32, action_20: 88, depend_action_20: 43);
			check(skill.ActionIds.Count == 20 && skill.ActionIds[10] == 77 && skill.ActionIds[19] == 88 && skill.DependedIds[10] == 32 &&
				skill.DependedIds[19] == 43, "The dormant skill row lost its upper slots.");
			check(ReferenceEquals(skill.ActionDataList.Single(), action) && action.DependActionId == 43 && replacement.DependActionId == 43,
				"A missing action shifted the dependency of a later slot.");
			var unit = new MasterUnitSkillData.UnitSkillData(main_skill_10: 23, main_skill_evolution_2: 31, main_skill_revolution_1: 32, sp_skill_revolution_2: 43);
			check(unit.MainSkillIds.Count == 10 && unit.MainSkillIds[9] == 23 && unit.MainSkillEvolutionIds[1] == 31 &&
				unit.MainSkillRevolutionIds.SequenceEqual([32, 0]) && unit.SpSkillRevolutionIds.SequenceEqual([0, 43]), "Unit skill forms or main slot count changed.");
		}
		finally { RuntimeBinding.Instance(typeof(ManagerSingleton<>), typeof(MasterDataManager), old); }
	}
}
