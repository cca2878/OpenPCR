using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Elements
{
	public class ExtraEquipSlot
	{
		public global::System.Int32 SerialId { get; private set; }
		public global::System.Int32 ExEquipmentId { get; private set; }
		public global::System.Int32 EnhancementPt { get; private set; }

		public List<ExtraEquipSubStatus> SubStatus { get; private set; }
		public global::System.Int32 AlcesFlag { get; private set; }

		[global::OpenPCR.Migration("79e6c931-fb40-4f6f-bc42-825e3cdb1b19")]
		public ExtraEquipSlot()
		{
			initializeExtraEquipSlot();
		}

		[global::OpenPCR.Migration("a544d30f-73d1-444e-9299-e222e1b16720")]
		public ExtraEquipSlot(ExtraEquipSlot _slot)
		{
			SerialId = _slot.SerialId;
			ExEquipmentId = _slot.ExEquipmentId;
			EnhancementPt = _slot.EnhancementPt;
			var newSubStatus = new List<ExtraEquipSubStatus>();
			if (_slot.SubStatus != null && _slot.SubStatus.Count > 0)
				_slot.SubStatus.ForEach(ss => newSubStatus.Add(new ExtraEquipSubStatus(ss.SlotNumber, ss.Status, ss.Step, ss.IsLock)));
			SubStatus = newSubStatus;
		}

		[global::OpenPCR.Migration("74bf7382-e80e-4053-a72e-4a3750c2ae7a")]
		private void initializeExtraEquipSlot()
		{
			SerialId = 0;
			ExEquipmentId = 0;
			EnhancementPt = 0;
			SubStatus = new List<ExtraEquipSubStatus>();
			AlcesFlag = 0;
		}
	}
}
