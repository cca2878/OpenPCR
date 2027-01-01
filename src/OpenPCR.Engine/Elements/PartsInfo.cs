using System;
using System.Collections.Generic;
using global::OpenPCR.Runtime.Api;

namespace Elements
{
	public class PartsInfo
	{
		public int parts_id { get; private set; }
		public long hp { get; private set; }

		[global::OpenPCR.Migration("f266767e-b63e-45a3-93b4-f453f8c671a0")]
		public PartsInfo()
		{
			initializePartsInfo();
		}

		[global::OpenPCR.Migration("49b57ed0-6e96-4b3b-ad95-a6271d85868f")]
		private void initializePartsInfo()
		{
			parts_id = 0;
			hp = 0L;
		}
	}
}
