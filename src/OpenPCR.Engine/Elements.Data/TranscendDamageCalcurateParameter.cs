namespace Elements.Data
{
	public class TranscendDamageCalcurateParameter
	{
		private TranscendDamageParameter transcendDamageParameter { get; set; }
		private long transcendDamageApplyCount { get; set; }

		[global::OpenPCR.Migration("d9e685d7-5399-45a4-baed-2a7d9f876c08")]
		public TranscendDamageCalcurateParameter(TranscendDamageParameter _parameter)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Connect Rank party damage enhancement");
		}

		[global::OpenPCR.Migration("c82bc4da-6119-451c-ab4c-9fbd6a60280d")]
		public double CalcTranscendDamage(double _damage, double _totalDamage)
			=> throw new global::OpenPCR.OutOfBoundaryException("Connect Rank party damage enhancement");

		[global::OpenPCR.Migration("a842d833-315c-47eb-9fbf-160b106cf9ca")]
		public bool IsSame(TranscendDamageParameter _otherParameter)
			=> throw new global::OpenPCR.OutOfBoundaryException("Connect Rank party damage enhancement");

		[global::OpenPCR.Migration("b703c67c-23b1-4f5e-b57b-59edb8d1b74b")]
		public void AddApplyCount()
			=> throw new global::OpenPCR.OutOfBoundaryException("Connect Rank party damage enhancement");

		[global::OpenPCR.Migration("ed2caa70-7a95-48e5-bf50-8214bc2827b1")]
		public int CompareTo(TranscendDamageCalcurateParameter _other)
			=> throw new global::OpenPCR.OutOfBoundaryException("Connect Rank party damage enhancement");
	}
}
