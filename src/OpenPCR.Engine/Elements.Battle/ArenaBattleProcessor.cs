using System.Collections.Generic;

namespace Elements.Battle
{
	public class ArenaBattleProcessor : BaseBattleProcessor
	{
		protected IBattleManagerForArenaBattleProcessor battleManager;

		[global::OpenPCR.Migration("17973f7e-bb13-48ed-a94b-8d5615bdd01f")]
		public ArenaBattleProcessor(IBattleManagerForArenaBattleProcessor _battleManager)
			: base(_battleManager, eBattleCategory.ARENA)
		{
			battleManager = _battleManager;
		}

		[global::OpenPCR.Migration("2f2c0572-52de-4709-9272-85671f5a05fc")]
		public override int GetSeed() => userData.ArenaParameters.Seed;
		[global::OpenPCR.Migration("4100a01f-677c-4362-81c4-11117acec0a1")]
		public override int GetFrameRate() => 30;
		[global::OpenPCR.Migration("0cce124d-2345-4e9e-bc29-4b0288d8c1db")]
		protected override long getEnemyUserViewerId() => userData.ArenaParameters.BattleViewerId;
		[global::OpenPCR.Migration("428fe383-a141-462c-99dc-e24793418b8f")]
		public override int GetSystemId() => (int)eSystemId.NORMAL_ARENA;
		[global::OpenPCR.Migration("47d6e65c-6dd0-45b5-a4b6-c020c7b8d433")]
		public override long GetTalentBonusPermyriad(int _talentId, int _count) => 0L;
		[global::OpenPCR.Migration("63e7ac7e-561e-4b07-ab43-e916a83a14ec")]
		public override bool IsShowEffectiveIcon(int _unitId) => false;
		[global::OpenPCR.Migration("1a335971-a9fa-408f-b0c3-b45e9a67fa5d")]
		public override List<UnitParameter> GetGenerateExtraEffectEnemy(int _waveIndex) => new List<UnitParameter>();
		[global::OpenPCR.Migration("afc60cba-554f-48a8-a913-1a75f2ad234e")]
		public override List<BattleManager.BonusEnemyData> GetExtraEffectEnemyData(BattleDefine.eExtraEffectExecTiming _timing) => new List<BattleManager.BonusEnemyData>();
		[global::OpenPCR.Migration("d5db74d7-57d9-44eb-ad70-b15460bb0f13")]
		public override void SortPosition(List<UnitCtrl> _unitList, float[] _searchAreaList, int[] _posList) => BattleUtil.SortPosition(_unitList, _searchAreaList, _posList, true);
		[global::OpenPCR.Migration("6a76a26a-14ea-487c-b00d-265bf5b2a61b")]
		public override double CalcEnemyDamageTpReduceRate(int _promotionLevel) => UnitUtility.CalcDamageTpReduceRate(tempData.DamageTpModifier.EnemyTeamLevel, _promotionLevel);

		[global::OpenPCR.Migration("5f91dd06-6f77-45df-9bd6-ec2dc2c915ee")]
		public override void Release()
		{
			base.Release();
			battleManager = null;
		}

		[global::OpenPCR.Migration("69252928-c5f5-4792-b489-9f6639640abc")]
		public override void FinishBattle()
		{
			if (battleManager.IsSuspendLose || tempData.BattleSkipState != eBattleSkipState.NOT_SKIPPING)
				throw new global::OpenPCR.OutOfBoundaryException("Only ordinary unskipped arena settlement is supported.");
			long defender = userData.ArenaParameters.GetSelectedSearchOpponent().ViewerId;
			long attacker = userData.UserInfo.ViewerId;
			var damage = createDamageUnitInfoList(defender, attacker).ToArray();
			var hp = battleManager.CreateUnitHpInfoList(defender, attacker).ToArray();
			global::OpenPCR.PreparedBattleResultOutput.CaptureArena(ManagerSingleton<ApiManager>.Instance,
				new global::OpenPCR.PreparedBattleResultOutput.ArenaWaveFinish((int)battleManager.BattleResult, battleManager.GetMiliLimitTime(), attacker, defender, hp, damage, tempData.UnitDamageInfoList.Count));
		}

		[global::OpenPCR.Migration("e385e4f7-0b03-469a-a279-a86b1f0c5712")]
		private List<UnitDamageInfo> createDamageUnitInfoList(long _enemyViewerId, long _myViewerId)
		{
			for (int index = 0; index < tempData.UnitDamageInfoList.Count; index++) tempData.UnitDamageInfoList[index].SetViewerId(_myViewerId);
			var result = new List<UnitDamageInfo>(tempData.UnitDamageInfoList);
			for (int index = 0; index < tempData.EnemyDamageInfoList.Count; index++) tempData.EnemyDamageInfoList[index].SetViewerId(_enemyViewerId);
			result.AddRange(tempData.EnemyDamageInfoList);
			return result;
		}
	}
}
