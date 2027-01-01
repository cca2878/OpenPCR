using System.Runtime.CompilerServices;

namespace Elements
{
	public class UnlockRarity6Slot
	{
		public global::System.Int32 QuestClear { get; private set; }
		public global::System.Int32 Slot1 { get; private set; }
		public global::System.Int32 Slot2 { get; private set; }
		public global::System.Int32 Slot3 { get; private set; }
		public global::System.Int32 Status1 { get; private set; }
		public global::System.Int32 Status2 { get; private set; }
		public global::System.Int32 Status3 { get; private set; }

		[global::OpenPCR.Migration("4cefa193-d249-4576-a831-78a103efccb8")]
		public UnlockRarity6Slot()
		{
			initializeUnlockRarity6Slot();
		}

		[global::OpenPCR.Migration("0560b4a8-fdbb-401b-92d5-1c324b9d5315")]
		private void initializeUnlockRarity6Slot()
		{
			QuestClear = 0;
			Slot1 = 0;
			Slot2 = 0;
			Slot3 = 0;
			Status1 = 0;
			Status2 = 0;
			Status3 = 0;
		}
	}
}
