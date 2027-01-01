using System;
using System.Collections.Generic;

namespace Elements.Data
{
	public class PartyEnhanceParameter
	{
		private Dictionary<eParamType, long> connectRankBuffParameters { get; set; }
		[global::OpenPCR.ImplicitMigration("1d533cf4-5631-4f2e-b508-ef70d8dcf7ac")]
		public IReadOnlyDictionary<eParamType, long> ConnectRankBuffParameterDictionary => connectRankBuffParameters;
		private List<TranscendDamageParameter> transcendDamageParameters { get; set; }
		[global::OpenPCR.ImplicitMigration("c15f40f8-1858-4670-a480-f64923dfd3c0")]
		public IReadOnlyList<TranscendDamageParameter> TranscendDamageParameterList => transcendDamageParameters;
		private ConnectRankTempData connectRankTempData { get; set; }

		[global::OpenPCR.Migration("52272fb8-d695-4c44-97b6-1487d754d9ca")]
		public PartyEnhanceParameter(List<UnitData> _unitDataList, ConnectRankTempData _connectRankTempData, int _systemId, Func<int, bool> _funcEnhanceTargetUnitCheck = null)
		{
			connectRankTempData = _connectRankTempData;
			connectRankBuffParameters = new Dictionary<eParamType, long>();
			transcendDamageParameters = new List<TranscendDamageParameter>();
			for (int i = 0; i < _unitDataList.Count; i++)
			{
				var unit = _unitDataList[i];
				int level = unit.GetConnectRankBonusLevel();
				// The system boost only multiplies rank bonuses. A zero level has no bonus rows.
				_funcEnhanceTargetUnitCheck?.Invoke(unit.Id);
				// The initial limit on a prepared Labyrinth NPC carries no rank bonus.
				bool npcLimit = _systemId == (int)eSystemId.LABYRINTH && unit.ConnectRankLimit == 3;
				if (level != 0 || (unit.ConnectRankLimit != 0 && !npcLimit))
					throw new global::OpenPCR.OutOfBoundaryException("Connect Rank party enhancements are unsupported.");
			}
		}
	}
}
