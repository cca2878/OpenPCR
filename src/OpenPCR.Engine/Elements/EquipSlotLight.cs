using System;
using System.Collections.Generic;

namespace Elements
{
	public class EquipSlotLight
	{
		public global::System.Boolean IsSlot { get; private set; }
		public global::System.Int32 EnhancementPt { get; private set; }
		public global::System.Int32 Rank { get; private set; }
		public bool IsSpecialized { get; private set; }

		[global::OpenPCR.Migration("570cb952-310e-45a3-9fc6-314e617d5351")]
		public EquipSlotLight()
		{
			initializeEquipSlotLight();
		}

		[global::OpenPCR.Migration("e6c49b17-3c29-4c49-8cae-c04c451e25e1")]
		private void initializeEquipSlotLight()
		{
			IsSlot = false;
			EnhancementPt = 0;
			Rank = 0;
			IsSpecialized = false;
		}
	}
}
