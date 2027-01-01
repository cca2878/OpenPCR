using System.Runtime.CompilerServices;

namespace Elements
{
	public class UnitHpInfoForFriendBattle
	{

		[global::OpenPCR.Migration("bd0a644c-d5f8-4a02-a717-4b36394a74f2")]
		private void initializeUnitHpInfoForFriendBattle() { viewer_id = 0L; unit_id = 0; hp = 0L; hp_rate = 0; }


		public long viewer_id { get; private set; }

		public int unit_id { get; private set; }

		public long hp { get; private set; }

		public int hp_rate { get; private set; }


		[global::OpenPCR.Migration("04a3e593-aa2d-4bce-a52f-8f7a27dbbbab")]
		public UnitHpInfoForFriendBattle()
		{ initializeUnitHpInfoForFriendBattle(); }
	}
}
