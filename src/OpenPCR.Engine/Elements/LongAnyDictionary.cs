using System;

namespace Elements
{
	public class LongAnyDictionary<TValue> : LongKeyCollectionBase
	{
		public const int DEFAULT_ARRAY_LENGTH = 64;

		private TValue[] valueArray;

		[global::OpenPCR.Migration("14d793f6-9045-44d4-ac82-dc33afff8592")]
		public LongAnyDictionary() : this(DEFAULT_ARRAY_LENGTH)
		{
		}

		[global::OpenPCR.Migration("a114a9fb-8c83-424f-b3aa-461d22ab9f0e")]
		public LongAnyDictionary(int _arraylength) : base(_arraylength)
		{
			valueArray = new TValue[_arraylength];
		}

		[global::OpenPCR.Migration("15428350-0089-4ae1-b526-15e660c168f9")]
		public override void Clear()
		{
			base.Clear();
			Array.Clear(valueArray, 0, valueArray.Length);
		}
	}
}
