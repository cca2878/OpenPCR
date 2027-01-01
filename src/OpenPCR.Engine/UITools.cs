using global::OpenPCR.Runtime.Api;

namespace OpenPCR.UICompat
{
	public static class UITools
	{
		[global::OpenPCR.Migration("4f4b3fa9-f4fd-47b7-8e74-db5da4927459")]
		public static bool GetActive(Behaviour mb)
		{
			return mb && mb.enabled && mb.gameObject.activeInHierarchy;
		}

		[global::OpenPCR.Migration("97ac0864-cc95-4396-8dce-65b38e428433")]
		public static bool GetActive(GameObject go)
		{
			return go && go.activeInHierarchy;
		}
	}
}
