using System.Collections.Generic;

namespace Elements
{
	public class eResourceId_DictComparer : IEqualityComparer<eResourceId>
	{


		[global::OpenPCR.Migration("f66fa930-74a4-4ca3-bf8f-e873a760bf5e")]
		public bool Equals(eResourceId _x, eResourceId _y)
		{
			return _x == _y;
		}

		[global::OpenPCR.Migration("f0780fd5-1609-45aa-a977-0fca72d257b9")]
		public int GetHashCode(eResourceId _obj)
		{
			return (int)_obj;
		}
	}
}
