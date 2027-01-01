using System.Globalization;

namespace OpenPCR.Foundation
{
	public static class XXHash64Utility
	{
		[global::OpenPCR.Migration("6d483aba-0b28-41b2-95e3-59cf832728b8")]
		public static ulong XXHash64StringToU64(string _hexString)
		{
			return ulong.TryParse(_hexString, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var result) ? result : 0UL;
		}
	}
}
