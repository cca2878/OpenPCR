using global::OpenPCR.Foundation;
using global::OpenPCR.Runtime.Api;
using System.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Common;
using Elements.Data;
using Elements.Utility;

namespace Elements
{
	public class UserData : Singleton<UserData>
	{
		public long ShioriMultiTargetBossReleaseUnixTime { get; private set; }


		private int currentFrame = -1;

		private long nowUnixTime;

		[global::OpenPCR.ImplicitMigration("f356ef9f-7d2f-43e7-847e-4d843437c037")]
		public DateTime NowDateTime => (TimeData ?? throw new global::OpenPCR.OutOfBoundaryException("No live server clock in a prepared battle.")).GetNowTime();

		public global::System.Collections.Generic.Dictionary<System.Int32, Elements.UserQuestInfo> QuestMapParameterDictionary { get; private set; }

		public int MainStoryArrivalNormalQuestId { get; private set; }


		public global::Elements.QuestStageParameter QuestStageParameter { get; private set; }
		public TimeData TimeData;
		private InventoryController inventoryController { get; }

		public UserInfo UserInfo { get; private set; }

		public UserClan UserClan { get; private set; }
		public int CurrentClanBattleMode { get; private set; }

		public List<RestrictionExtraEquip> RestrictionExtraEquips { get; set; }
		private List<RestrictionExtraEquip> temporaryRestrictionExtraEquips { get; set; }

		[global::OpenPCR.Migration("9509ea0b-7873-4713-ac45-83c5d545bd06")]
		public void SetClanBattleRestrictionExtraEquip()
		{
			foreach (RestrictionExtraEquip temp in temporaryRestrictionExtraEquips)
			{
				if (!RestrictionExtraEquips.Any(data => (int)data.UnitId == (int)temp.UnitId && (int)data.SerialId == (int)temp.SerialId))
					RestrictionExtraEquips.Add(new RestrictionExtraEquip(temp.SerialId, temp.UnitId));
			}
		}


		public int EnergyRecoveryRateMax { get; set; }

		public long NowUnixTime
		{
			[global::OpenPCR.Migration("c5574f97-c28c-4e40-8094-87bc5805644e")]
			get
			{
				int frameCount = Time.frameCount;
				if (currentFrame != frameCount)
				{
					nowUnixTime = TimeUtil.ToUnixTime(NowDateTime);
					currentFrame = frameCount;
				}
				return nowUnixTime;
			}
		}

		public InitSettingParameter InitSettingParameter { get; private set; }

		public Dictionary<int, UnitParameter> UnitParameterDictionary { get; private set; }

		private Dictionary<ePartyType, int[]> partyDictionary { get; set; }

		public ArenaParameters ArenaParameters { get; private set; }
		public GrandArenaParameters GrandArenaParameters { get; private set; }

		[global::OpenPCR.Migration("033b5ae8-c5ed-4753-ac60-36dff59e0ac4")]
		public UserData()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Account construction requires the client. Supply the prepared account, clock and inventory.");
		}

		[global::OpenPCR.Migration("b70a8500-6859-46a8-a67d-c3e6c24b83bb")]
		public ExtraEquipPair SearchExtraEquip(int _serialId)
		{
			if (inventoryController == null)
				throw new global::OpenPCR.OutOfBoundaryException("Extra equipment inventory is not bound.");
			return inventoryController.SearchExtraEquip(_serialId);
		}

		[global::OpenPCR.Migration("37c789a2-7d1d-4869-9d58-b0aaceedd5e5")]
		public bool IsEmptyParty(ePartyType _partyType)
		{
			return System.Linq.Enumerable.All(partyDictionary[_partyType], id => id == 0);
		}

		[global::OpenPCR.Migration("db5bc3b0-e864-4e58-aa39-6f85d232250b")]
		public int[] FindPartyUnitIdArray(ePartyType _partyType)
		{
			if (_partyType is ePartyType.ARENA or ePartyType.CLAN_BATTLE or ePartyType.TRIAL_BATTLE
				or ePartyType.LABYRINTH or ePartyType.LABYRINTH_EX_1 or ePartyType.LABYRINTH_EX_2 or ePartyType.LABYRINTH_EX_3
				or ePartyType.GRAND_ARENA_1 or ePartyType.GRAND_ARENA_2 or ePartyType.GRAND_ARENA_3)
			{
				// The request contains resolved decks, including explicit empty EX slots.
				if (partyDictionary.TryGetValue(_partyType, out var party)) return party;
				throw new global::OpenPCR.OutOfBoundaryException("Missing prepared party: " + _partyType);
			}
			throw new global::OpenPCR.OutOfBoundaryException("Unsupported party: " + _partyType);
		}
	}
}
