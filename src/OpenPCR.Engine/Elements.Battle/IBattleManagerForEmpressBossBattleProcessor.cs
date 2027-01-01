namespace Elements.Battle
{
	public interface IBattleManagerForEmpressBossBattleProcessor : IBattleManagerForBaseBattleProcessor
	{
		void StartCoroutineBossLose();
		eBattleClearType GetAutoClearType();
	}
}
