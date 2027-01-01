using System.Collections.Generic;
namespace Elements
{
	public class eStateIconType_DictComparer : IEqualityComparer<eStateIconType>
	{

		[global::OpenPCR.Migration("9c4cbd4c-a087-4973-acbd-53da10dc0c58")]
		public bool Equals(eStateIconType _x, eStateIconType _y) => _x == _y;
		[global::OpenPCR.Migration("b284f43f-949c-46f7-b681-1cca315e8a86")]
		public int GetHashCode(eStateIconType _obj) => (int)_obj;
	}
}
