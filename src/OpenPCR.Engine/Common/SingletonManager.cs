using System.Collections.Generic;

namespace Common
{
	[global::OpenPCR.ImplicitMigration("3748dc26-e57f-487d-8429-fe9bb46bf8c5")]
	public static class SingletonManager
	{
		private static List<IDestroyInstance> singletonList = new List<IDestroyInstance>();

		[global::OpenPCR.Migration("dc9056c4-1c3d-468b-bec2-d95751c743fc")]
		public static void OnCreateinstance(IDestroyInstance _instance)
		{
			singletonList.Add(_instance);
		}
	}
}
