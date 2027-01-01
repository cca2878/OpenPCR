using global::OpenPCR.UICompat;
using global::OpenPCR.Runtime.Api;
using global::OpenPCR.Foundation;
using System;

namespace Elements
{
	public class FullScreenFade : MonoBehaviour
	{
		[SerializeField]
		private TweenAlpha fadeTween;
		[global::OpenPCR.ImplicitMigration("851ab3e2-a54f-4831-b0a6-503eb81b40bb")]
		public float Duration => fadeTween.duration;

		[global::OpenPCR.Migration("9d5e5752-2756-4c01-812b-9c6257efbc5d")]
		public FullScreenFade()
		{
		}



		[global::OpenPCR.Migration("87de676b-dd95-43f4-883d-dadb7ebadbc9")]
		public void FadeOut(bool _resetsInitialAlpha = true, Action _onFinished = null)
		{
			fadeTween.SetOnFinished(() => _onFinished.Call());
			if (_resetsInitialAlpha)
				fadeTween.ResetToBeginning();
			fadeTween.PlayForward();
		}
	}
}
