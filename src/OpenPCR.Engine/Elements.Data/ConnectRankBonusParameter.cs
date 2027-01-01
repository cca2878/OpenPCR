namespace Elements.Data
{
	public class ConnectRankBonusParameter
	{
		public int MaxBonusLevel { get; private set; }
		public long PrimaryValue { get; private set; }
		public long SecondaryValue { get; private set; }

		[global::OpenPCR.Migration("0fd3a8fb-447c-45af-9dde-67da27817c14")]
		public ConnectRankBonusParameter(int _maxBonusLevel, long _primary, long _secondary)
		{
			MaxBonusLevel = _maxBonusLevel;
			PrimaryValue = _primary;
			SecondaryValue = _secondary;
		}
	}
}
