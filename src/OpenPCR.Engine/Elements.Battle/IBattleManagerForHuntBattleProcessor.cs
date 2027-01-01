namespace Elements.Battle
{
	public interface IBattleManagerForHuntBattleProcessor : IBattleManagerForBaseBattleProcessor
	{
		void SetBattleResult(eBattleResult result);
		eBattleClearType GetAutoClearType();
	}
}
