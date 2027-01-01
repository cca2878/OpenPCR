using global::OpenPCR.Runtime.Api;

namespace Elements
{
	public class BattleDefineData : ScriptableObject
	{

		[global::OpenPCR.Runtime.Api.SerializeField]
		private int suspendAbuseWarningThresholdCount;

		[global::OpenPCR.ImplicitMigration("4af6603e-65cf-4cf2-98f0-f3cbbd114ce9")]
		public int SuspendAbuseWarningThresholdCount => suspendAbuseWarningThresholdCount;


		[global::OpenPCR.Migration("59f96339-5619-47fa-9859-337139232bca")]
		public BattleDefineData()
		{
			suspendAbuseWarningThresholdCount = 40;
		}
	}
}
