using global::OpenPCR.Foundation;
using System;

namespace OpenPCR.Foundation
{
	public class TimeData
	{
		private static readonly DateTime UNIX_EPOCH;
		public const int NEXT_DAY_HOUR = 5;

		private DateTime nextDayTime;
		private long serverTime;
		private long connectClientTime;
		private DateTime connectClientDateTime;

		[global::OpenPCR.Migration("241506c2-ca4e-49ea-bb89-02541a610a4d")]
		static TimeData()
		{
			UNIX_EPOCH = new DateTime(1970, 1, 1, 0, 0, 0, 0);
		}

		[global::OpenPCR.Migration("deced4ae-3f7b-4637-8dd3-47c2dbac36c9")]
		public TimeData()
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.TimeData::.ctor()");
		}

		[global::OpenPCR.Migration("1eb74979-1cb5-4324-b836-078699497715")]
		public DateTime GetNowTime()
		{
			return TimeUtil.GetNowTime(serverTime, connectClientTime);
		}
	}
}
