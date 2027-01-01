using global::OpenPCR.Runtime.Api;

namespace OpenPCR.UICompat
{

	public class RealTime : MonoBehaviour
	{
		[global::OpenPCR.ImplicitMigration("1b8846fa-5cc9-4c45-ae08-85863c4a78fe")]
		public static float time => Time.unscaledTime;
		[global::OpenPCR.ImplicitMigration("a307d237-731d-4b60-a863-8d0c57b1b333")]
		public static float deltaTime => Time.unscaledDeltaTime;


	}

}
