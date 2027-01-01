using System.Collections.Generic;

namespace Elements
{
	public class TowerUtility
	{
		[global::OpenPCR.Migration("9b969313-36fd-461f-a463-9eb8ef392636")]
		public static eBattleClearType SearchExtraClearType(List<eBattleClearType> _autoFlagList)
		{
			eBattleClearType result = _autoFlagList[0];
			for (int i = 1; i < _autoFlagList.Count; i++)
				if (_autoFlagList[i] != result) return eBattleClearType.MANUAL;
			return result;
		}
	}
}
