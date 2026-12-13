using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenPCR.Growth;
using OpenPCR.Host;

namespace OpenPCR.ServerImport;

/// <summary>The training-ground support from the support unit list response.</summary>
public static class ServerTrial
{
	/// <summary>
	/// The <c>support_unit_list[].unit_data</c> entry of the chosen character, for <see cref="BattleParty.WithSupport"/>. Several
	/// members may lend the same character; the owner's viewer ID then selects one, as the battle start request does.
	/// </summary>
	public static RawSupportUnit Support(ServerResponse supportList, int unitId, long? ownerViewerId = null)
	{
		ArgumentNullException.ThrowIfNull(supportList);
		var entries = supportList.Require("support_unit_list");
		if (entries.ValueKind != JsonValueKind.Array) throw new InvalidDataException("support_unit_list must be an array.");
		var matches = entries.EnumerateArray().Where(e => e.TryGetProperty("unit_data", out var data) && data.TryGetProperty("id", out var id) && id.GetInt32() == unitId &&
			(ownerViewerId is null || e.TryGetProperty("owner_viewer_id", out var owner) && owner.GetInt64() == ownerViewerId)).ToArray();
		if (matches.Length != 1)
			throw new InvalidDataException($"support_unit_list has {matches.Length} entries for {unitId}" + (ownerViewerId is null && matches.Length > 1 ? "; give the owner's viewer ID." : "."));
		var unit = matches[0].GetProperty("unit_data").Deserialize<WireSupportUnit>(ServerResponse.Wire) ?? throw new InvalidDataException("Missing unit_data.");
		return BattlePlanner.Support(unit);
	}
}
