using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
namespace Elements.Data
{
	public class LabyrinthTempData : IRelicTempData
	{
		public List<Dictionary<int, LabyrinthUnitResultInfo>> UnitResultInfoDictionaryList;
		public List<TowerUnit> ExEnemyUnitList;
		public List<DungeonQueryUnit> AlreadyDeadExEnemyList;
		public List<TowerWaveResultInfo> ExWaveResultInfoList;
		public int CurrentExPartyIndex { get; set; }
		public List<eBattleClearType> ExWaveClearTypeList { get; private set; }
		public Dictionary<int, UnitParameter> UnitParameterDictionary { get; set; }
		public int EnterId { get; set; }
		public int BlockId { get; set; }
		public int Difficulty { get; set; }
		public List<int> ReinforcementNodeList { get; set; }
		[global::OpenPCR.Migration("3f9fffb1-6e3c-4f3c-9d82-3179ed0fe149")]
		public int GetTargetValueForGiveValueAdditiveAction(LabyrinthDefine.eRelicAdditiveValueType _type)
		{
			int type = (int)_type;
			if (type >= (int)LabyrinthDefine.eRelicAdditiveValueType.RELIC_MARK_COUNT)
				return CountRelicMark(type - (int)LabyrinthDefine.eRelicAdditiveValueType.RELIC_MARK_COUNT);
			if (type != (int)LabyrinthDefine.eRelicAdditiveValueType.OWN_ALL_UNIT_COUNT &&
				(type < (int)LabyrinthDefine.eRelicAdditiveValueType.OWN_ROLE_UNIT_COUNT || type > (int)LabyrinthDefine.eRelicAdditiveValueType.ALPHA_RUPEE_NUM))
				throw new InvalidOperationException("Invalid relic additive value type: " + _type);
			return global::OpenPCR.PreparedLabyrinthInputs.Require(this).TargetValue(type);
		}

		[global::OpenPCR.Migration("eb52bc95-bce2-448f-921b-d7bebcac92e1")]
		public int CountRelicMark(int _relicMarkId)
		{
			return global::OpenPCR.PreparedLabyrinthInputs.Require(this).TargetValue(unchecked((int)LabyrinthDefine.eRelicAdditiveValueType.RELIC_MARK_COUNT + _relicMarkId));
		}

		[global::OpenPCR.Migration("e1734949-c0b0-464d-b94d-2b2c8aecd6c2")]
		public LabyrinthTempData()
		{ throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.LabyrinthTempData::.ctor (full Labyrinth account and map state)"); }
	}

}
