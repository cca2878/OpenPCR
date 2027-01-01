using System;

namespace OpenPCR.Foundation
{
	public class TimeUtil
	{
		private static DateTime UNIX_EPOCH { get; }

		[global::OpenPCR.Migration("bf23190e-ed82-43c7-a347-ac6450ab7532")]
		static TimeUtil()
		{
			UNIX_EPOCH = new DateTime(1970, 1, 1, 8, 0, 0, 0);
		}

		[global::OpenPCR.Migration("7b8fc56d-29e7-4ce8-9d59-dc34a0c9b7e9")]
		public static DateTime GetNowTime(long serverTime, long connectClientTime)
		{
			DateTime epoch = UNIX_EPOCH;
			long deviceOperatingTime = TimeNativePlugin.GetDeviceOperatingTime();
			long seconds = unchecked(serverTime - connectClientTime + deviceOperatingTime);
			return epoch.AddSeconds(Convert.ToDouble(seconds));
		}

		[global::OpenPCR.Migration("53253a62-425d-464a-941c-00db53061abc")]
		public static long ToUnixTime(DateTime dateTime)
		{
			return global::OpenPCR.NativeNumeric.ToInt64((dateTime - UNIX_EPOCH).TotalSeconds);
		}
	}
}
