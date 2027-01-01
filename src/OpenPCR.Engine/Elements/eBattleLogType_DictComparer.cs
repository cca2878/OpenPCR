using System.Collections.Generic;

namespace Elements
{
	public class eBattleLogType_DictComparer : IEqualityComparer<eBattleLogType>
	{


		[global::OpenPCR.Migration("1eb93e77-24fd-4320-9665-7f875ee5bc99")]
		public bool Equals(eBattleLogType _x, eBattleLogType _y)
		{
			return _x == _y;
		}

		[global::OpenPCR.Migration("050a0147-2c28-4b4a-b9f1-653107d9c588")]
		public int GetHashCode(eBattleLogType _obj)
		{
			return (int)_obj;
		}
	}
}
