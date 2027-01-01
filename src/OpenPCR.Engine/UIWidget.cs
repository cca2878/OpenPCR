using global::OpenPCR.Runtime.Api;
using System;

namespace OpenPCR.UICompat
{
	public class UIWidget : UIRect
	{
		[global::OpenPCR.Migration("1777f024-181f-49cc-a407-3cc383bfe94e")]
		public enum Pivot
		{
			TopLeft,
			Top,
			TopRight,
			Left,
			Center,
			Right,
			BottomLeft,
			Bottom,
			BottomRight
		}

		[global::OpenPCR.Migration("f64cac4d-cfdd-4013-b1ab-a9a544516650")]
		public enum AspectRatioSource
		{
			Free,
			BasedOnWidth,
			BasedOnHeight
		}

		[SerializeField]
		protected Color mColor = Color.white;
		[SerializeField]
		protected Pivot mPivot = Pivot.Center;
		[SerializeField]
		protected int mWidth = 100;
		[SerializeField]
		protected int mHeight = 100;
		public bool autoResizeBoxCollider;
		public AspectRatioSource keepAspectRatio;
		public float aspectRatio = 1f;
		[NonSerialized]
		public UIPanel panel;
		[NonSerialized]
		public UIGeometry geometry = new UIGeometry();
		[NonSerialized]
		public bool fillGeometry = true;
		[NonSerialized]
		protected bool mPlayMode = true;
		[NonSerialized]
		protected Vector4 mDrawRegion = new Vector4 { z = 1f, w = 1f };
		[NonSerialized]
		private bool mIsVisibleByAlpha = true;
		[NonSerialized]
		private bool mIsVisibleByPanel = true;
		[NonSerialized]
		private bool mIsInFront = true;
		[NonSerialized]
		private bool mMoved;
		[NonSerialized]
		public UIDrawCall drawCall;
		[NonSerialized]
		protected Vector3[] mCorners = new Vector3[4];
		[NonSerialized]
		private int mAlphaFrameID = -1;
		private int mMatrixFrame = -1;

		public virtual Material material
		{
			[global::OpenPCR.Migration("3e1bc658-8eef-4876-84cc-2c8bfa8495b3")]
			get { return null; }
			[global::OpenPCR.Migration("50674cd4-4b73-47c6-99f0-061d38e95a01")]
			set { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIWidget::set_material(OpenPCR.Runtime.Api.Material):System.Void"); }
		}

		public virtual Texture mainTexture
		{
			[global::OpenPCR.Migration("dd98cad7-b1db-468c-9d44-472e4cfdf30a")]
			get
			{
				Material mat = material;
				return mat != null ? mat.mainTexture : null;
			}
			[global::OpenPCR.Migration("cf670ddc-83f3-439d-a570-776a72a7213b")]
			set { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIWidget::set_mainTexture(OpenPCR.Runtime.Api.Texture):System.Void"); }
		}

		public int width
		{
			[global::OpenPCR.Migration("e88fe496-6b79-4914-ba4b-f8032fa347a2")]
			get { return mWidth; }
			[global::OpenPCR.Migration("8842810a-054d-4555-80e5-bbe74573c883")]
			set
			{
				int min = minWidth;
				if (value < min) value = min;
				if (mWidth == value || keepAspectRatio == AspectRatioSource.BasedOnHeight) return;
				if (isAnchoredHorizontally)
					throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIWidget::set_width(System.Int32):System.Void");
				SetDimensions(value, mHeight);
			}
		}

		public Vector4 drawRegion
		{
			[global::OpenPCR.Migration("08941de2-cf32-4209-8e9c-dfbff45e696b")]
			get { return mDrawRegion; }
			[global::OpenPCR.Migration("7c3131a3-a242-46d1-ab43-7f3024cb0a4f")]
			set
			{
				float x = mDrawRegion.x - value.x;
				float y = mDrawRegion.y - value.y;
				float z = mDrawRegion.z - value.z;
				float w = mDrawRegion.w - value.w;
				if (x * x + y * y + z * z + w * w < 9.9999994e-11f) return;
				mDrawRegion = value;
				if (autoResizeBoxCollider)
					throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIWidget::set_drawRegion(OpenPCR.Runtime.Api.Vector4):System.Void");
				MarkAsChanged();
			}
		}

		public Color color
		{
			[global::OpenPCR.Migration("396b028a-ea9d-4981-9361-18f3a5316c9c")]
			get { return mColor; }
			[global::OpenPCR.Migration("dc2a014a-fa4a-43f9-a825-87ab5563a2c8")]
			set
			{
				float r = mColor.r - value.r;
				float g = mColor.g - value.g;
				float b = mColor.b - value.b;
				float a = mColor.a - value.a;
				if (r * r + g * g + b * b + a * a < 9.9999994e-11f) return;
				bool alphaChanged = mColor.a != value.a;
				mColor = value;
				Invalidate(alphaChanged);
			}
		}

		public override float alpha
		{
			[global::OpenPCR.Migration("356ad016-514e-4d26-8ba3-bbc10fd3294e")]
			get { return mColor.a; }
			[global::OpenPCR.Migration("c25bd089-8ea2-4d03-bee2-b2edf780eebd")]
			set
			{
				if (mColor.a != value)
				{
					mColor.a = value;
					Invalidate(true);
				}
			}
		}

		[global::OpenPCR.ImplicitMigration("5ea3d5bd-5006-42d8-ae24-f71953d5f221")]
		public virtual int minWidth => 2;

		public virtual Vector4 border
		{
			[global::OpenPCR.Migration("f64108a3-962b-4ba0-8162-c49b193aa281")]
			get { return default; }
			[global::OpenPCR.Migration("630b2568-570a-41db-8016-c42e1af655e6")]
			set { }
		}

		[global::OpenPCR.Migration("909dc5d8-7f9e-40f6-88e9-6406e91f469e")]
		public UIWidget()
		{
		}

		[global::OpenPCR.Migration("5aac5429-73bb-4187-9ffe-9a76b7bcfb45")]
		public void SetDimensions(int w, int h)
		{
			if (w == mWidth && h == mHeight) return;
			mWidth = w;
			mHeight = h;
			switch (keepAspectRatio)
			{
				case AspectRatioSource.Free:
					aspectRatio = (float)w / h;
					break;
				case AspectRatioSource.BasedOnWidth:
					mHeight = global::OpenPCR.NativeNumeric.ToInt32(Math.Round(w / aspectRatio));
					break;
				case AspectRatioSource.BasedOnHeight:
					mWidth = global::OpenPCR.NativeNumeric.ToInt32(Math.Round(h * aspectRatio));
					break;
			}
			mMoved = true;
			if (autoResizeBoxCollider)
				throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIWidget::SetDimensions(System.Int32,System.Int32):System.Void");
			MarkAsChanged();
		}

		[global::OpenPCR.Migration("ea168aa4-252a-4484-9f44-3d23365f02d9")]
		public override void Invalidate(bool includeChildren)
		{
			mChanged = true;
			mAlphaFrameID = -1;
			if (panel != null)
				throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIWidget::Invalidate(System.Boolean):System.Void");
			if (includeChildren) base.Invalidate(true);
		}

		[global::OpenPCR.Migration("1904b228-9ab9-419e-8231-c7b88ec2ae7b")]
		public void RemoveFromPanel()
		{
			if (panel != null)
				throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIWidget::RemoveFromPanel():System.Void");
			drawCall = null;
		}

		[global::OpenPCR.Migration("efd8d546-2494-43b4-a98b-ef014a4ae79a")]
		public virtual void MarkAsChanged()
		{
			if (!UITools.GetActive(this)) return;
			mChanged = true;
			if (panel != null && enabled && UITools.GetActive(gameObject) && !mPlayMode)
				throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIWidget::MarkAsChanged():System.Void");
		}
	}
}
