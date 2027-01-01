namespace Elements
{
	public abstract class ManagerSingleton<T> : ManagerBase
	{
		protected abstract void onInit();



		[global::OpenPCR.Migration("2eae4282-345b-45f8-a6f9-86d0b7b75562")]
		public sealed override void DestroyInstance()
		{
			Instance = default(T);
		}

		public static T Instance { get; private set; }
	}
}
