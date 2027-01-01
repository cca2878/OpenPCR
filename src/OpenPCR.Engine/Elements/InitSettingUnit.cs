using System.Collections.Generic;

namespace Elements
{
	public class InitSettingUnit
	{
		public Dictionary<int, int> RarityToMemoryPieceCoin = new Dictionary<int, int>();
		[global::OpenPCR.Migration("8e5a2b9e-a10d-490a-bb78-80141f61e578")]
		public InitSettingUnit(UnitSetting _ini)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.InitSettingUnit::.ctor(Elements.UnitSetting) (shop settings)");
		}
	}
}
