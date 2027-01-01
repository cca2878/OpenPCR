using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Elements;

namespace OpenPCR.Growth;

public sealed partial class GrowthCalculator
{
	[global::OpenPCR.Migration("2eb85d49-8b26-4e72-9dd0-e0d3f48249cc")]
	[global::OpenPCR.Migration("f31af77c-0b3f-457c-bd5b-10ff55cdbf81")]
	internal int getEquipmentParam(List<ExtraEquipSlot> slots, int index, int type)
	{
		if (slots.Count == 0) return 0;
		var slot = slots[index];
		if ((int)slot.SerialId != 0) return InventoryEquipmentParam(slot.SerialId, type);
		if ((int)slot.ExEquipmentId == 0) return 0;
		var other = master.Find("ex_equipment_data", "ex_equipment_id", slot.ExEquipmentId);
		if (other is null) return 0;
		int result = GetExEquipmentIntValue(other, type, CalcExtraEquipEnhanceLv(other.Int("rarity"), slot.EnhancementPt));
		if (other.Int("rarity") > 4)
		{
			var group = master.Find("ex_equipment_sub_status_group", "ex_equipment_id", slot.ExEquipmentId);
			if (group is not null && slot.SubStatus is not null)
				foreach (var sub in slot.SubStatus) if ((int)sub.Status == type) result = unchecked(result + SubValue(group.Int("group_id"), type, sub.Step));
		}
		return result;
	}
	private RawExEquipment InventoryEquipment(int serial) => ActiveInput.ExEquipment.TryGetValue(serial, out var item)
		? item : throw new InvalidDataException("Missing EX inventory serial: " + serial);
	[global::OpenPCR.Migration("bb4ab24b-493b-4041-8422-d241b2d8662a")]
	private int InventoryEquipmentParam(int serial, int type)
	{
		var info = InventoryEquipment(serial);
		int id = info.ExEquipmentId;
		var row = master.Require("ex_equipment_data", "ex_equipment_id", id);
		int value = GetExEquipmentIntValue(row, type, CalcExtraEquipEnhanceLv(row.Int("rarity"), info.EnhancementPt));
		if (row.Int("rarity") == 5)
			foreach (var sub in info.SubStatus ?? throw new InvalidDataException("EX inventory sub-status list is null: " + info.SerialId))
				if (sub.Status == type)
					value = unchecked(value + SubValue(master.Require("ex_equipment_sub_status_group", "ex_equipment_id", id).Int("group_id"), type, sub.Step));
		return value;
	}
	private GrowthMasterData.Row[] EnhanceRows(int rarity) => master.GroupBy("ex_equipment_enhance_data", "rarity", rarity);
	[global::OpenPCR.Migration("ca949f8f-8b1d-4992-b2cf-49ff53f27b3f")]
	private int CalcExtraEquipEnhanceLv(int rarity, int point)
	{
		if (rarity > 4) return 0;
		var rows = EnhanceRows(rarity);
		foreach (var row in rows) if (row.Int("total_point") > point) return row.Int("enhance_level") - 1;
		return rows.Last().Int("enhance_level");
	}
	[global::OpenPCR.Migration("5ea5ec9e-f90a-484d-85c7-be54d3572d5a")]
	[global::OpenPCR.Migration("bf8dd25e-db5a-4998-b34e-eaae5c2c9331")]
	private int GetExEquipmentIntValue(GrowthMasterData.Row row, int type, int enhance)
	{
		int value = row.Int("default_" + Columns[type - 1]);
		if (row.Int("rarity") == 5) return value;
		int max = EnhanceRows(row.Int("rarity")).Length;
		if (max == 0 || enhance < 0 || enhance > max) throw new InvalidDataException("EX enhancement outside Native cache range.");
		return OpenPCR.NativeNumeric.ToInt32(Math.Ceiling(((double)enhance / max) * unchecked(row.Int("max_" + Columns[type - 1]) - value) + value));
	}
	[global::OpenPCR.Migration("30991ef0-929a-43b3-88e2-ba160b1cc829")]
	private int SubValue(int group, int type, int step)
	{
		var row = master.Require("ex_equipment_sub_status", "group_id", group, "status", type);
		if (step is < 1 or > 5) throw new InvalidDataException($"EX sub-status group {group}, status {type}: invalid step {step}.");
		return row.Int("value_" + step);
	}
}
