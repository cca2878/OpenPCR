using System.Collections;

namespace Elements.Battle.Core
{
	public class FollowUpDamageData
	{
		public bool IsPhysicalFollowUpDamage { get; set; }
		public double FollowUpDamageLimit { get; set; }
		public double FollowUpDamageRate { get; set; }
		public double Timer { get; set; }
		public UnitCtrl Owner { get; set; }
		public eStateIconType IconType { get; set; }

		[global::OpenPCR.Migration("9b065beb-e84e-4229-b1d5-5458fdcb9ed1")]
		public FollowUpDamageData()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Follow-up damage (action_type 134)");
		}

		[global::OpenPCR.Migration("04020279-51dd-42ef-9b20-0b47d60dfc35")]
		public double CalcFollowUpDamage(double _totalDamage)
			=> throw new global::OpenPCR.OutOfBoundaryException("Follow-up damage (action_type 134)");

		[global::OpenPCR.Migration("6f2e0ea6-0739-4814-8361-147831e301b6")]
		public void StartTimer()
			=> throw new global::OpenPCR.OutOfBoundaryException("Follow-up damage (action_type 134)");

		[global::OpenPCR.Migration("4539b32d-577c-4f14-9e16-40f0e1031b4a")]
		private IEnumerator updateTimer()
			=> throw new global::OpenPCR.OutOfBoundaryException("Follow-up damage (action_type 134)");
	}
}
