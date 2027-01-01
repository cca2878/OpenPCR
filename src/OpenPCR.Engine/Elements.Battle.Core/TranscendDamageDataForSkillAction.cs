using global::OpenPCR.Foundation;
using System;
using System.Collections;

namespace Elements.Battle.Core
{
	public class TranscendDamageDataForSkillAction
	{
		[global::OpenPCR.ImplicitMigration("42b65b6c-d43e-4786-bb2a-a8e061aa7b93")]
		[global::OpenPCR.ImplicitMigration("9ad8756a-bc46-4c9a-9184-dbb69f491acb")]
		public double TranscendLimit { get; set; }
		[global::OpenPCR.ImplicitMigration("07b514ac-2cfc-45f6-a3fe-989786ac6d89")]
		[global::OpenPCR.ImplicitMigration("d060cc9e-dac2-4b5b-ae56-fd3e58b55ee1")]
		public double TranscendRate { get; set; }
		[global::OpenPCR.ImplicitMigration("a906c436-4451-414f-b4ce-8d2472324375")]
		[global::OpenPCR.ImplicitMigration("f63f865d-c9fc-42c3-9412-367ae3307add")]
		public double Timer { get; set; }
		[global::OpenPCR.ImplicitMigration("4772a899-342a-4521-aaf5-0c981abca032")]
		[global::OpenPCR.ImplicitMigration("68c37041-6561-4a20-b358-9ea10bcecccd")]
		public UnitCtrl Target { get; set; }

		[global::OpenPCR.Migration("7604be1e-03ab-47ec-8948-79690c89d323")]
		public TranscendDamageDataForSkillAction()
		{
		}

		[global::OpenPCR.Migration("e69f5cbb-b555-48e8-a596-d5c1cb31d1da")]
		public double CalcTranscendDamage(double _damage, double _totalDamage)
		{
			if (_totalDamage == 0.0) return 0.0;
			return Math.Min(TranscendRate * _totalDamage, TranscendLimit) * _damage / _totalDamage;
		}

		[global::OpenPCR.Migration("407047ad-54bb-4bd2-bdd0-8cc964228ead")]
		public void StartTimer()
		{
			Target.AppendCoroutine(updateTimer(), ePauseType.SYSTEM, null);
		}

		[global::OpenPCR.Migration("d0b4aaab-3caa-4c75-b92b-1de2b85f8554")]
		private IEnumerator updateTimer()
		{
			var state = Target.ComponentState;
			var abnormal = Target.ComponentAbnormal;
			while (true)
			{
				yield return null;
				Timer -= Target.DeltaTimeForPause;
				if (Timer < 0.0 || state.IsDead || state.IdleOnly) break;
			}
			abnormal.TranscendDamageListForSkillAction.Remove(this);
			if (abnormal.TranscendDamageListForSkillAction.Count == 0)
				abnormal.OnChangeState.Call(eStateIconType.TRANSCEND_DAMAGE, false);
		}
	}
}
