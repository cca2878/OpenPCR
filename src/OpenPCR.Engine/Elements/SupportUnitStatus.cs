using System;
using System.Collections.Generic;

namespace Elements
{
	public class SupportUnitStatus
	{
		public global::System.String OwnerName { get; private set; }
		public global::System.Int64 OwnerViewerId { get; private set; }
		public UnitDataLight UnitData { get; private set; }
		public int SupportPosition { get; private set; }
		public global::System.Int32 UserPositionStatus { get; private set; }
		public UnitData UnitParamData { get; private set; }

		[global::OpenPCR.Migration("12048b5c-e7fe-494b-bdea-b83c44bec44e")]
		public SupportUnitStatus()
		{
			initializeSupportUnitStatus();
		}

		[global::OpenPCR.Migration("8c27a736-4727-4815-a9d8-57be12e905d8")]
		private void initializeSupportUnitStatus()
		{
			OwnerName = null;
			OwnerViewerId = 0L;
			UnitData = null;
			SupportPosition = 0;
			UserPositionStatus = 0;
		}
	}
}
