using global::OpenPCR.ImageEffects;
using global::OpenPCR.Runtime.Api;
namespace Elements
{

	public unsafe class @BlurOptimized : global::OpenPCR.ImageEffects.PostEffectsBase
	{


		public float @blurSize;


		[global::OpenPCR.Migration("690df071-0eb7-4182-b2e3-38f4d623725f")]
		public @BlurOptimized() { throw new global::OpenPCR.OutOfBoundaryException("Elements.BlurOptimized::.ctor()"); }
	}
}

public unsafe static class @TimeNativePlugin
{


	[global::OpenPCR.Migration("a731a7e1-96ad-455f-9a4f-5ee5fba17a18")]
	public static long @GetDeviceOperatingTime() { throw new global::OpenPCR.OutOfBoundaryException("TimeNativePlugin::GetDeviceOperatingTime():System.Int64"); }
}
namespace OpenPCR.ImageEffects
{

	public unsafe class @ImageEffectBase : global::OpenPCR.Runtime.Api.MonoBehaviour
	{


		[global::OpenPCR.Migration("afe314a5-fc3f-497e-aa92-4594fbbaef58")]
		public @ImageEffectBase() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.ImageEffects.ImageEffectBase::.ctor()"); }
	}
}
namespace OpenPCR.ImageEffects
{

	public unsafe class @MotionBlur : global::OpenPCR.ImageEffects.ImageEffectBase
	{


		[global::OpenPCR.Migration("8cff5933-8f67-4b78-9136-275da53e8d46")]
		public @MotionBlur() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.ImageEffects.MotionBlur::.ctor()"); }
	}
}
namespace OpenPCR.ImageEffects
{

	public unsafe class @PostEffectsBase : global::OpenPCR.Runtime.Api.MonoBehaviour
	{


		[global::OpenPCR.Migration("d03fb7f5-66b4-49dc-8b21-88ac7e6cc2ab")]
		public @PostEffectsBase() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.ImageEffects.PostEffectsBase::.ctor()"); }
	}
}
