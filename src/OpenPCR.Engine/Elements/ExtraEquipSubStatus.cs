
namespace Elements
{
	public class ExtraEquipSubStatus
	{
		public global::System.Int32 SlotNumber { get; private set; }
		public global::System.Int32 Status { get; private set; }
		public global::System.Int32 Step { get; private set; }
		public global::System.Boolean IsLock { get; private set; }

		[global::OpenPCR.Migration("be14367d-8f52-4357-80fe-f71683725734")]
		public ExtraEquipSubStatus() { initializeExtraEquipSubStatus(); }
		[global::OpenPCR.Migration("7f72eb41-aba4-4c43-9c4d-d6465ca3b8e8")]
		public ExtraEquipSubStatus(int _slotNumber, int _status, int _step, bool _isLock)
		{
			SlotNumber = _slotNumber;
			Status = _status;
			Step = _step;
			IsLock = _isLock;
		}
		[global::OpenPCR.Migration("18a0e28d-7397-4176-96e7-3e49669a68e9")]
		private void initializeExtraEquipSubStatus()
		{
			SlotNumber = 0;
			Status = 0;
			Step = 0;
			IsLock = false;
		}
	}
}
