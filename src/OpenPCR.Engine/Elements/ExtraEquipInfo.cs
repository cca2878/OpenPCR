using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Elements
{
	public class ExtraEquipInfo
	{
		public global::System.Int32 SerialId { get; private set; }
		public global::System.Int32 ExEquipmentId { get; private set; }
		public global::System.Int32 EnhancementPt { get; private set; }
		public global::System.Int32 Rank { get; private set; }
		public global::System.Int32 ProtectionFlag { get; private set; }
		public List<ExtraEquipSubStatus> SubStatus { get; private set; }
		public int IsAlcesPending { get; private set; }

		[global::OpenPCR.Migration("9dd05b91-740a-4125-80c7-2e5b9661a399")]
		public ExtraEquipInfo()
		{
			initializeExtraEquipInfo();
		}

		[global::OpenPCR.Migration("0ac16e5c-2ada-4cdd-aa77-f6482e80b25f")]
		private void initializeExtraEquipInfo()
		{
			SerialId = 0;
			ExEquipmentId = 0;
			EnhancementPt = 0;
			Rank = 0;
			ProtectionFlag = 0;
			SubStatus = new List<ExtraEquipSubStatus>();
			IsAlcesPending = 0;
		}
	}
}
