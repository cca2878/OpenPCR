using System.Collections.Generic;
using Elements.Battle.Core;

namespace Elements.Data
{
	public class ConnectRankTempData
	{
		private Dictionary<(int RoleId, int Rank, AttackActionBase.eAttackType AttackType), IReadOnlyDictionary<eParamType, long>> statusCache { get; }
		private Dictionary<int, IReadOnlyDictionary<ConnectRankDefine.eBonusType, ConnectRankBonusParameter>> bonusCache { get; }

		[global::OpenPCR.Migration("aad5e88d-bbfb-4b8f-9b4d-ee9ab7e437de")]
		public ConnectRankTempData()
		{
			statusCache = new Dictionary<(int, int, AttackActionBase.eAttackType), IReadOnlyDictionary<eParamType, long>>();
			bonusCache = new Dictionary<int, IReadOnlyDictionary<ConnectRankDefine.eBonusType, ConnectRankBonusParameter>>();
		}
	}
}
