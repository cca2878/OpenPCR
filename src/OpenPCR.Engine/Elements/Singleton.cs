using Common;

namespace Elements
{
	public class Singleton<T> : IDestroyInstance where T : class, IDestroyInstance, new()
	{
		[global::OpenPCR.Migration("f4ebcc78-44d6-40e3-9e5d-f5c27df335a2")]
		protected Singleton()
		{
			Instance = null;
		}

		[global::OpenPCR.Migration("4f3710e2-d2ed-487a-9e42-5d9655aa31e1")]
		public void DestroyInstance()
		{
			Instance = null;
		}

		public static T Instance { get; private set; }
	}
}
