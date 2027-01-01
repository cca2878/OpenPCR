using global::Elements;
using global::OpenPCR.Runtime.Api;
namespace Elements
{
	public class ExceptUIRoot : global::SingletonMonoBehaviour<global::Elements.ExceptUIRoot>
	{
		public static global::OpenPCR.Runtime.Api.Transform Transform { [global::OpenPCR.Migration("ac157510-075a-486d-aea8-84faab7bcdce")] get { return Instance.transform; } }

		[global::OpenPCR.Migration("c9084707-1db9-49c8-a2bb-cda1a8213cd2")]
		public ExceptUIRoot()
		{
		}
	}
}
