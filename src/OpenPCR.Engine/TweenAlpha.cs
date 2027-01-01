using global::OpenPCR.Runtime.Api;

namespace OpenPCR.UICompat
{
	[global::OpenPCR.ImplicitMigration("d931d749-3c35-4953-8b2e-316fd2e0b490")]
	public class TweenAlpha : UITweener
	{
		public float from = 1f;
		public float to = 1f;

		private bool mCached;
		private UIRect mRect;
		private Material mMat;
		private SpriteRenderer mSr;

		[global::OpenPCR.Migration("d220271c-87eb-429d-a1fc-d76f613d0b2b")]
		private void Cache()
		{
			mCached = true;
			mRect = GetComponent<UIRect>();
			mSr = GetComponent<SpriteRenderer>();
			if (mRect == null && mSr == null)
			{
				Renderer renderer = GetComponent<Renderer>();
				if (renderer != null) mMat = renderer.material;
				if (mMat == null) mRect = GetComponentInChildren<UIRect>();
			}
		}

		public float value
		{
			[global::OpenPCR.Migration("7da4c5aa-b90a-409d-80e7-c684a7fdf8ed")]
			get
			{
				if (!mCached) Cache();
				if (mRect != null) return mRect.alpha;
				if (mSr != null) return mSr.color.a;
				return mMat != null ? mMat.color.a : 1f;
			}
			[global::OpenPCR.Migration("7647cba9-5fd8-4292-b099-aaea73b2319f")]
			set
			{
				if (!mCached) Cache();
				if (mRect != null)
				{
					mRect.alpha = value;
				}
				else if (mSr != null)
				{
					Color color = mSr.color;
					color.a = value;
					mSr.color = color;
				}
				else if (mMat != null)
				{
					Color color = mMat.color;
					color.a = value;
					mMat.color = color;
				}
			}
		}

		[global::OpenPCR.Migration("fca250d0-e515-4688-b2b5-17e031a68e79")]
		protected override void OnUpdate(float factor, bool isFinished)
		{
			value = Mathf.Lerp(from, to, factor);
		}
	}
}
