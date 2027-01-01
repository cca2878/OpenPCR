using System.Runtime.CompilerServices;

namespace Elements
{
	public class EquipSlot
	{
		public global::System.Int32 Id { get; private set; }
		public global::System.Boolean IsSlot { get; private set; }
		public global::System.Int32 EnhancementLevel { get; private set; }
		public global::System.Int32 EnhancementPt { get; private set; }
		public global::System.Int32 Rank { get; private set; }
		public bool IsSpecialized { get; private set; }
		public global::System.Int32 Status { get; private set; }

		[global::OpenPCR.Migration("c44c17d8-5fef-42ab-a5df-4802b48cf962")]
		public EquipSlot()
		{
			initializeEquipSlot();
		}

		[global::OpenPCR.Migration("8d55db03-cf03-4bb1-bae2-6caa3ada6d6e")]
		private void initializeEquipSlot()
		{
			Id = 0;
			IsSlot = false;
			EnhancementLevel = 0;
			EnhancementPt = 0;
			Rank = 0;
			IsSpecialized = false;
			Status = 0;
		}
	}
}
