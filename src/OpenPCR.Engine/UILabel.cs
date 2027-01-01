using global::OpenPCR.Runtime.Api;
using System;

namespace OpenPCR.UICompat
{
	public class UILabel : UIWidget
	{
		[global::OpenPCR.Migration("269181e2-6704-4e34-82de-b19051082a4f")]
		public enum Overflow
		{
			ShrinkContent,
			ClampContent,
			ResizeFreely,
			ResizeHeight,
			ScalingWidth
		}

		[global::OpenPCR.Migration("23f61a18-4f61-4755-80f5-1ad9f4423478")]
		public enum Crispness
		{
			Never,
			OnDesktop,
			Always
		}

		public Crispness keepCrispWhenShrunk = Crispness.OnDesktop;
		[SerializeField]
		private string mText = string.Empty;
		[SerializeField]
		private int mFontSize = 16;
		[SerializeField]
		private bool mEncoding = true;
		[SerializeField]
		private Color mEffectColor = Color.black;
		[SerializeField]
		private UIText.SymbolStyle mSymbols = UIText.SymbolStyle.Normal;
		[SerializeField]
		private Vector2 mEffectDistance = new Vector2(2f, 2f);
		[SerializeField]
		private Overflow mOverflow = Overflow.ClampContent;
		[SerializeField]
		private Color mGradientTop = Color.white;
		[SerializeField]
		private Color mGradientBottom = new Color(0.7f, 0.7f, 0.7f, 1f);
		[SerializeField]
		private int mSpacingY = 2;
		[SerializeField]
		private float mFloatSpacingY = 2f;
		[SerializeField]
		private float rubyScale = 0.53f;
		[SerializeField]
		private float rubyMargin = 0.53f;
		[SerializeField]
		private float dotScale = 0.8f;
		[SerializeField]
		private float dotMargin = 0.62f;
		[SerializeField]
		private bool mMultiline = true;
		[NonSerialized]
		private float mDensity = 1f;
		[NonSerialized]
		private bool mShouldBeProcessed = true;
		[NonSerialized]
		private Vector2 mCalculatedSize;
		[NonSerialized]
		private float mScale = 1f;
		[NonSerialized]
		private float mWidthScale = 1f;

		[global::OpenPCR.Migration("57277b4a-5c54-4cb6-85d6-fd53ce8601ca")]
		public UILabel()
		{
		}
	}
}
