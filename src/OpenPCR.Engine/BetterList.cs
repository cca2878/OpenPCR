using System.Reflection;

namespace OpenPCR.UICompat
{
	[DefaultMember("Item")]
	public class BetterList<T>
	{
		public T[] buffer;
		public int size;

		[global::OpenPCR.Migration("eaaa6d40-1c26-4404-b1f5-3e8d33fa2e03")]
		public BetterList()
		{
		}
	}
}
