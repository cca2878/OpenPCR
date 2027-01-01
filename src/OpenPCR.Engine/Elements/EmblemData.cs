using System.Runtime.CompilerServices;

namespace Elements
{
	public class EmblemData
	{
		public global::System.Int32 EmblemId { get; private set; }
		public global::System.Int32 ExValue { get; private set; }

		[global::OpenPCR.Migration("4d8b8538-6738-42e8-afde-c9be778d2a19")]
		public EmblemData()
		{
			initializeEmblemData();
		}

		[global::OpenPCR.Migration("5ce30ba0-3714-4ba2-a05b-65b19ac2e191")]
		private void initializeEmblemData()
		{
			EmblemId = 0;
			ExValue = 0;
		}
	}
}
