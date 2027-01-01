using System.Collections.Generic;

namespace Elements
{
	public class AnimKitManager : ManagerSingleton<AnimKitManager>
	{
		private LongAnyDictionary<List<string>> animationNameDictionary = new LongAnyDictionary<List<string>>();

		[global::OpenPCR.Migration("4b3cdca7-8975-4869-89f5-cc14ebe91e00")]
		public AnimKitManager()
		{
		}

		[global::OpenPCR.Migration("c3ec80e1-1cf3-4d33-80f3-6434e2746538")]
		protected override void onInit()
		{
			ResetAllData();
		}

		[global::OpenPCR.Migration("e0fdc9f5-79e9-4e58-b326-7dd63469cae9")]
		public void ResetAllData()
		{
			animationNameDictionary.Clear();
		}

		[global::OpenPCR.Migration("534b106a-daaf-43d3-8aae-eb91926de65a")]
		public static int SelectResourceIndexFromUnitIdWeaponId(eAnimKitBinaryAnimationId _binaryAnimationId, int _unitId, int _motionType)
		{
			int result = -1;
			switch (_binaryAnimationId)
			{
				case eAnimKitBinaryAnimationId.COMMON_BATTLE:
					if (_motionType == 0)
					{
						if (!UnitUtility.IsEnemyUnit(_unitId))
						{
							result = _unitId;
						}
					}
					else
					{
						result = _motionType;
					}

					break;
				case eAnimKitBinaryAnimationId.COMMON_ROOM:
				case eAnimKitBinaryAnimationId.UNIQUE_ROOM:
				case eAnimKitBinaryAnimationId.TOPIC_TALK:
				case eAnimKitBinaryAnimationId.EKD:
				case eAnimKitBinaryAnimationId.OMP:
				case eAnimKitBinaryAnimationId.UEK:
				case eAnimKitBinaryAnimationId.NYX:
				case eAnimKitBinaryAnimationId.PKB:
				case eAnimKitBinaryAnimationId.CGG:
				case eAnimKitBinaryAnimationId.MHP:
				case eAnimKitBinaryAnimationId.NOP:
				case eAnimKitBinaryAnimationId.BLB_DRAMA:
				case eAnimKitBinaryAnimationId.WAC:
				case eAnimKitBinaryAnimationId.LSV:
				case eAnimKitBinaryAnimationId.DSB:
				case eAnimKitBinaryAnimationId.FPC:
				case eAnimKitBinaryAnimationId.APG:
				case eAnimKitBinaryAnimationId.RAG:
				case eAnimKitBinaryAnimationId.NBB:
				case eAnimKitBinaryAnimationId.BSM:
					result = ((_motionType != 0) ? _motionType : _unitId);
					break;
				case eAnimKitBinaryAnimationId.BATTLE:
				case eAnimKitBinaryAnimationId.ROOM_ITEM:
				case eAnimKitBinaryAnimationId.ROOM_ITEM_UNIQUE:
				case eAnimKitBinaryAnimationId.EVENT:
				case eAnimKitBinaryAnimationId.MAP:
				case eAnimKitBinaryAnimationId.MINIGAME:
				case eAnimKitBinaryAnimationId.TRAVEL_TOP_ROOM_UNIT:
				case eAnimKitBinaryAnimationId.TRAVEL_TOP_BATTLE_UNIT:
				case eAnimKitBinaryAnimationId.TRAVEL_TOP_DRAMA_ROOM_UNIT:
				case eAnimKitBinaryAnimationId.TRAVEL_TOP_DRAMA_BATTLE_UNIT:
				case eAnimKitBinaryAnimationId.TRAVEL_EX_DRAMA_ROOM_UNIT:
				case eAnimKitBinaryAnimationId.TRAVEL_EX_DRAMA_BATTLE_UNIT:
				case eAnimKitBinaryAnimationId.TRAVEL_ROUND_DRAMA_ROOM_UNIT:
				case eAnimKitBinaryAnimationId.TRAVEL_ROUND_DRAMA_BATTLE_UNIT:
				case eAnimKitBinaryAnimationId.EVENT2:
				case eAnimKitBinaryAnimationId.LABYRINTH_EVENT_DRAMA_ROOM_UNIT:
				case eAnimKitBinaryAnimationId.LABYRINTH_EVENT_DRAMA_BATTLE_UNIT:
				case eAnimKitBinaryAnimationId.CINEMA_ROOM:
					result = _unitId;
					break;
				case eAnimKitBinaryAnimationId.POSING:
				case eAnimKitBinaryAnimationId.SMILE:
				case eAnimKitBinaryAnimationId.DEFEAT:
				case eAnimKitBinaryAnimationId.RUN_JUMP:
				case eAnimKitBinaryAnimationId.NO_WEAPON:
				case eAnimKitBinaryAnimationId.RACE:
				case eAnimKitBinaryAnimationId.DEAR:
				case eAnimKitBinaryAnimationId.CINEMA_BATTLE:
					result = ((_motionType == 0) ? _unitId : 0);
					break;
				case eAnimKitBinaryAnimationId.LOADING:
					result = ((_unitId != 900000 && _motionType != 0) ? _motionType : _unitId);
					break;
			}

			return result;
		}
	}
}
