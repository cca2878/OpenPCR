using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;

namespace OpenPCR.Host;

/// <summary>Raw masterdata dependencies for resource preparation; no growth or game-side SetUp calculations.</summary>
internal sealed record MasterSkillInput(int SkillId, double CastTime, IReadOnlyList<int> ActionIds, IReadOnlyList<int> DependedIds);
internal sealed record MasterActionInput(int ActionId, int ActionType);

internal sealed class MasterInputs
{
	private readonly SqliteConnection database;
	internal MasterInputs(SqliteConnection database) { this.database = database; }
	public MasterSkillInput Skill(int skillId)
	{
		using var command = database.CreateCommand();
		command.CommandText = "SELECT * FROM skill_data WHERE skill_id=$id";
		command.Parameters.AddWithValue("$id", skillId);
		using var reader = command.ExecuteReader();
		if (!reader.Read()) throw new InvalidDataException("Missing skill_data.skill_id=" + skillId);
		return ReadSkill(skillId, reader.GetDouble(reader.GetOrdinal("skill_cast_time")), name => reader.GetInt32(reader.GetOrdinal(name)));
	}

	internal static MasterSkillInput ReadSkill(int skillId, double castTime, Func<string, int> column)
	{
		var actions = new int[SkillInputValidation.SlotCount];
		var depended = new int[SkillInputValidation.SlotCount];
		for (int i = 0; i < actions.Length; i++)
		{
			actions[i] = column("action_" + (i + 1));
			depended[i] = column("depend_action_" + (i + 1));
		}
		SkillInputValidation.RequireSlots(skillId, actions, depended);
		return new MasterSkillInput(skillId, castTime, actions, depended);
	}

	public MasterActionInput Action(int actionId)
	{
		using var command = database.CreateCommand();
		command.CommandText = "SELECT action_id, action_type, action_detail_1, action_value_3 FROM skill_action WHERE action_id=$id";
		command.Parameters.AddWithValue("$id", actionId);
		using var reader = command.ExecuteReader();
		if (!reader.Read()) throw new InvalidDataException("Missing skill_action.action_id=" + actionId);
		int type = checked((ushort)reader.GetInt32(1));
		SkillInputValidation.RequireAction(actionId, type, reader.GetInt32(2), reader.GetDouble(3));
		return new MasterActionInput(actionId, type);
	}
}
