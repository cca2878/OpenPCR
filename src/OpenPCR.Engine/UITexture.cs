using global::OpenPCR.UICompat;
using global::OpenPCR.Runtime.Api;
using System;

namespace OpenPCR.UICompat
{

	public class UITexture : UIBasicSprite
	{
		[SerializeField]
		private Rect mRect = new Rect(0f, 0f, 1f, 1f);
		[SerializeField]
		private Texture mTexture;
		[SerializeField]
		private Material mMat;
		[SerializeField]
		private Shader mShader;
		[SerializeField]
		private Vector4 mBorder;
		[NonSerialized]
		private int mPMA = -1;

		public override Texture mainTexture
		{
			[global::OpenPCR.Migration("1c88a886-61a0-4f62-837a-dbe06a354c0f")]
			get
			{
				if (mTexture != null) return mTexture;
				return mMat != null ? mMat.mainTexture : null;
			}

			[global::OpenPCR.Migration("8dc9e9b4-4184-4123-a6a3-668698f94169")]
			set
			{
				if (mTexture == value) return;
				if (drawCall != null && drawCall.widgetCount == 1 && mMat == null)
				{
					mTexture = value;
					drawCall.mainTexture = value;
					return;
				}
				RemoveFromPanel();
				mTexture = value;
				mPMA = -1;
				MarkAsChanged();
			}
		}

		public override Material material
		{
			[global::OpenPCR.Migration("251364a1-e515-435c-a5eb-7ebc86dcba77")]
			get
			{
				return mMat;
			}

			[global::OpenPCR.Migration("142940aa-7b6a-4ee4-b653-36bd53acef9d")]
			set
			{
				if (mMat == value) return;
				RemoveFromPanel();
				mShader = null;
				mMat = value;
				mPMA = -1;
				MarkAsChanged();
			}
		}

		public override Vector4 border
		{
			[global::OpenPCR.Migration("7cd4ed64-b9e1-44ad-ba41-b28c9ccfd939")]
			get { return mBorder; }
			[global::OpenPCR.Migration("eeeb1f4e-a904-478c-beed-596e228b25bb")]
			set
			{
				float x = mBorder.x - value.x;
				float y = mBorder.y - value.y;
				float z = mBorder.z - value.z;
				float w = mBorder.w - value.w;
				if (x * x + y * y + z * z + w * w < 9.9999994e-11f) return;
				mBorder = value;
				MarkAsChanged();
			}
		}

		[global::OpenPCR.Migration("4e14f989-d1ce-4c02-ab7a-b28fe60ac9db")]
		public UITexture()
		{
		}
	}
}
