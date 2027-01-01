using global::OpenPCR.UICompat;
using global::OpenPCR.Runtime.Api;
using System;
using System.Collections.Generic;

namespace OpenPCR.UICompat
{

	public class UISprite : UIBasicSprite
	{

		[SerializeField]
		private string mSpriteName;
		[SerializeField]
		private bool mFillCenter = true;
		[NonSerialized]
		protected UISpriteData mSprite;
		[NonSerialized]
		private bool mSpriteSet;

		public string spriteName
		{
			[global::OpenPCR.Migration("64020594-34ff-44ce-8da8-2fb858143b4f")]
			get
			{
				return mSpriteName;
			}

			[global::OpenPCR.Migration("0f39b6dd-a3e1-44be-bff8-7aebc1f90572")]
			set
			{
				if (string.IsNullOrEmpty(value))
				{
					if (string.IsNullOrEmpty(mSpriteName)) return;
					mSpriteName = string.Empty;
				}
				else
				{
					if (mSpriteName == value) return;
					mSpriteName = value;
				}
				mSprite = null;
				mSpriteSet = false;
				mChanged = true;
			}
		}

		public override int minWidth
		{
			[global::OpenPCR.Migration("958f4d86-3018-4ad9-85dc-ef6505b9b6dd")]
			get
			{
				if (type == Type.Sliced || type == Type.Advanced)
					throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UISprite::get_minWidth():System.Int32");
				return base.minWidth;
			}
		}

		[global::OpenPCR.Migration("a9d69d2b-6acb-402f-a824-28c7049d368a")]
		public UISprite()
		{
		}
	}
}
