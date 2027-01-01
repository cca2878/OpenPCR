using System.Collections.Generic;

namespace Elements.Battle
{
	public interface IBattleManagerForInvasionBattleProcessor : IBattleManagerForBaseBattleProcessor
	{
		List<UnitCtrl> UnitList { get; }
		List<UnitCtrl> EnemyList { get; }
		eBattleClearType GetAutoClearType();
		void OpenInvasionResultDialog();
	}
}
