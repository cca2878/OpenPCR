using global::OpenPCR.Runtime.Api;
using System;

namespace OpenPCR.UICompat
{
	public class UI2DSprite : UIBasicSprite
	{
		[SerializeField]
		private Sprite mSprite;
		[SerializeField]
		private Vector4 mBorder;
		[SerializeField]
		private float mPixelSize = 1f;
		public Sprite nextSprite;
		[NonSerialized]
		private int mPMA = -1;

		public Sprite sprite2D
		{
			[global::OpenPCR.Migration("77e6c5ff-797f-4607-ac07-254631da15c2")]
			get { return mSprite; }
			[global::OpenPCR.Migration("fa0a2556-bbb8-4060-bc37-f179fb61d600")]
			set
			{
				if (mSprite == value) return;
				RemoveFromPanel();
				mSprite = value;
				nextSprite = null;
				throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UI2DSprite::set_sprite2D(OpenPCR.Runtime.Api.Sprite):System.Void");
			}
		}

		[global::OpenPCR.Migration("af3c422a-c49f-4ce7-bd05-b4373fa0e978")]
		public UI2DSprite()
		{
		}
	}
}
