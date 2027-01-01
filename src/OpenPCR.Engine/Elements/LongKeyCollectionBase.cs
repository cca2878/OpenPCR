using System;

namespace Elements
{
	public class LongKeyCollectionBase
	{
		protected long[] keyArray;
		protected int count;

		[global::OpenPCR.Migration("3ffef186-f527-4fab-9a61-3cd9b9a01906")]
		public LongKeyCollectionBase(int _arraylength)
		{
			keyArray = new long[_arraylength];
			count = 0;
		}

		[global::OpenPCR.Migration("852d41db-f128-4ec2-b517-6c529df995af")]
		public virtual void Clear()
		{
			count = 0;
			Array.Clear(keyArray, 0, keyArray.Length);
		}
	}
}
