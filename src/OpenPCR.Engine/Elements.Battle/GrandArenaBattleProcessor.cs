using System.Collections.Generic;

namespace Elements.Battle
{
	public class GrandArenaBattleProcessor : BaseBattleProcessor
	{
		private IBattleManagerForGrandArenaBattleProcessor battleManager;

		[global::OpenPCR.Migration("316bbd34-ea34-4d49-a82f-674d83be88c9")]
		public GrandArenaBattleProcessor(IBattleManagerForGrandArenaBattleProcessor _battleManager)
			: base(_battleManager, eBattleCategory.GRAND_ARENA)
		{
			battleManager = _battleManager;
		}

		[global::OpenPCR.Migration("830dfeec-5522-4375-adfa-81d2898fa747")]
		public override int GetSeed() => userData.GrandArenaParameters.Seed;
		[global::OpenPCR.Migration("6923bfaf-93d1-488b-bed9-c72f4050350a")]
		public override int GetFrameRate() => 30;
		[global::OpenPCR.Migration("7a5b7899-b780-4a11-bf21-e6aeddc9e227")]
		protected override long getEnemyUserViewerId() => userData.GrandArenaParameters.BattleViewerId;
		[global::OpenPCR.Migration("69247579-e610-4aa6-8b0a-3f51a0e79824")]
		public override int GetSystemId() => (int)eSystemId.GRAND_ARENA;
		[global::OpenPCR.Migration("528a808a-8790-41cd-8c42-7a3bcf07c481")]
		public override long GetTalentBonusPermyriad(int _talentId, int _count) => 0L;
		[global::OpenPCR.Migration("7ad655ac-91a7-4a48-a9d3-8409bb7ccc92")]
		public override bool IsShowEffectiveIcon(int _unitId) => false;
		[global::OpenPCR.Migration("0c4dd61d-f68a-4210-a5fe-076decc18fb6")]
		public override List<UnitParameter> GetGenerateExtraEffectEnemy(int _waveIndex) => new List<UnitParameter>();
		[global::OpenPCR.Migration("f32b36d1-4528-4c0c-9c39-e9112a26b6cf")]
		public override List<BattleManager.BonusEnemyData> GetExtraEffectEnemyData(BattleDefine.eExtraEffectExecTiming _timing) => new List<BattleManager.BonusEnemyData>();
		[global::OpenPCR.Migration("880b49e1-ca26-4bb5-b916-d9a60642a272")]
		public override void SortPosition(List<UnitCtrl> _unitList, float[] _searchAreaList, int[] _posList) => BattleUtil.SortPosition(_unitList, _searchAreaList, _posList, true);
		[global::OpenPCR.Migration("33b19adb-c6ac-43fe-9d21-d8bcf38495e5")]
		public override double CalcEnemyDamageTpReduceRate(int _promotionLevel) => UnitUtility.CalcDamageTpReduceRate(tempData.DamageTpModifier.EnemyTeamLevel, _promotionLevel);

		[global::OpenPCR.Migration("db591c47-a6bc-4685-b63a-b7e197e0ad14")]
		public override void Release()
		{
			base.Release();
			battleManager = null;
		}

		[global::OpenPCR.Migration("8e3f4ad1-cb95-4200-97ff-29a5200b8af6")]
		public override void FinishBattle()
		{
			if (battleManager.IsSuspendLose || tempData.BattleSkipState != eBattleSkipState.NOT_SKIPPING)
				throw new global::OpenPCR.OutOfBoundaryException("Only ordinary unskipped Grand Arena settlement is supported.");
			var allies = new List<UnitDamageInfo>(tempData.UnitDamageInfoList);
			var enemies = new List<UnitDamageInfo>(tempData.EnemyDamageInfoList);
			long attacker = userData.UserInfo.ViewerId;
			long defender = userData.GrandArenaParameters.BattleViewerId;
			var hp = battleManager.CreateUnitHpInfoList(defender, attacker).ToArray();
			int remain = battleManager.GetMiliLimitTime();
			int count = allies.Count;
			allies.AddRange(enemies);
			global::OpenPCR.PreparedBattleResultOutput.CaptureArena(ManagerSingleton<ApiManager>.Instance,
				new global::OpenPCR.PreparedBattleResultOutput.ArenaWaveFinish((int)battleManager.BattleResult, remain, attacker, defender, hp, allies.ToArray(), count));
		}
	}
}
