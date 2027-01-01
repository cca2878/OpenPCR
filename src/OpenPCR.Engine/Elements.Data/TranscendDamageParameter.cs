namespace Elements.Data
{
	public class TranscendDamageParameter
	{
		public long TranscendDamageRate { get; private set; }
		public long TranscendDamageLimit { get; private set; }

		[global::OpenPCR.Migration("19efa430-6670-4d4d-a22f-7f1cc71efd3f")]
		public TranscendDamageParameter(long _transcendDamageRate, long _transcendDamageLimit)
		{
			TranscendDamageRate = _transcendDamageRate;
			TranscendDamageLimit = _transcendDamageLimit;
		}
	}
}
