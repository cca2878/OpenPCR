using global::OpenPCR.Runtime.Api;
namespace OpenPCR.Foundation
{
	public class OverrideApplication
	{
		public static int targetFrameRate
		{
			[global::OpenPCR.Migration("29d688f0-0e3e-4657-9051-3becf233fd59")]
			get => global::OpenPCR.Runtime.Api.Application.targetFrameRate;
			[global::OpenPCR.Migration("45efb4b1-365f-43a5-8506-fe718be0d7e9")]
			set => global::OpenPCR.Runtime.Api.Application.targetFrameRate = value;
		}
	}
}
