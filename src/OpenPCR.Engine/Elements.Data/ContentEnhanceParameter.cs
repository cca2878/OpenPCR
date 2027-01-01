using System.Collections.Generic;
using Elements.Utility;

namespace Elements.Data
{
	public class ContentEnhanceParameter
	{
		public UnitDefine.eParameterEnhanceType BuffParameterEnhanceType { get; private set; }
		private Dictionary<eParamType, long> buffParameterDictionary { get; set; }
		[global::OpenPCR.ImplicitMigration("bc513ff8-e664-45bd-a07e-63ca966204d2")]
		public Dictionary<eParamType, long> BuffParameterDictionary => buffParameterDictionary;
		private Dictionary<eParamType, long> relicPassiveParameter { get; set; } = new Dictionary<eParamType, long>();
		[global::OpenPCR.ImplicitMigration("14ac56af-4e42-4e38-9b0e-b703acbe249d")]
		public Dictionary<eParamType, long> RelicPassiveParameter => relicPassiveParameter;

		[global::OpenPCR.Migration("7d737582-11d9-46a6-80ee-085b57b72eeb")]
		public ContentEnhanceParameter(LabyrinthTempData _labyrinthTempData)
		{
			BuffParameterEnhanceType = UnitDefine.eParameterEnhanceType.LABYRINTH;
			buffParameterDictionary = LabyrinthUtility.CalcLabyrinthEnhancedBuffParam(_labyrinthTempData.ReinforcementNodeList);
			relicPassiveParameter = LabyrinthUtility.CalcLabyrinthRelicPassiveParam(_labyrinthTempData);
		}

		[global::OpenPCR.Migration("11068a3c-ff32-44ef-b866-a8d6dc238794")]
		public ContentEnhanceParameter(InvasionTempData _invasionTempData)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Invasion relic enhancements are unsupported.");
		}
	}
}
