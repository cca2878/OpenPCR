using global::OpenPCR.Runtime.Api;
using System;

namespace OpenPCR.UICompat
{
	public abstract class UIBasicSprite : UIWidget
	{
		[global::OpenPCR.Migration("0ab739b5-2462-45ca-8a8c-51afcefa44c5")]
		public enum Type
		{
			Simple,
			Sliced,
			Tiled,
			Filled,
			Advanced
		}

		[global::OpenPCR.Migration("25b32a8c-fa10-4b37-a108-c8749f9405e5")]
		public enum FillDirection
		{
			Horizontal,
			Vertical,
			Radial90,
			Radial180,
			Radial360
		}

		[global::OpenPCR.Migration("1bd1ef61-117d-4d09-98fa-0fb6f04bf1da")]
		public enum AdvancedType
		{
			Invisible,
			Sliced,
			Tiled
		}

		[SerializeField]
		protected Type mType;
		[SerializeField]
		protected FillDirection mFillDirection = FillDirection.Radial360;
		[SerializeField]
		protected float mFillAmount = 1f;
		[SerializeField]
		protected bool mInvert;
		public AdvancedType centerType = AdvancedType.Sliced;
		public AdvancedType leftType = AdvancedType.Sliced;
		public AdvancedType rightType = AdvancedType.Sliced;
		public AdvancedType bottomType = AdvancedType.Sliced;
		public AdvancedType topType = AdvancedType.Sliced;

		public virtual Type type
		{
			[global::OpenPCR.Migration("a2077dc4-43e5-4ee1-87d6-3c86f966f826")]
			get { return mType; }
			[global::OpenPCR.Migration("af7e6a79-5269-41f2-8984-67e9546bbfa3")]
			set
			{
				if (mType == value) return;
				mType = value;
				MarkAsChanged();
			}
		}

		public FillDirection fillDirection
		{
			[global::OpenPCR.Migration("269f096f-4658-4936-bbbf-5f3bfe834d56")]
			get { return mFillDirection; }
			[global::OpenPCR.Migration("03566644-22a4-4d8f-9497-8a24edad32c1")]
			set
			{
				if (mFillDirection == value) return;
				mFillDirection = value;
				mChanged = true;
			}
		}

		public float fillAmount
		{
			[global::OpenPCR.Migration("17569010-362e-4a78-a41d-a5627f75e15c")]
			get { return mFillAmount; }
			[global::OpenPCR.Migration("3734a78f-bc8b-4756-b014-bbafbbbcd813")]
			set
			{
				float amount = Mathf.Clamp01(value);
				if (mFillAmount == amount) return;
				mFillAmount = amount;
				mChanged = true;
			}
		}

		public bool invert
		{
			[global::OpenPCR.Migration("25c4459f-ba2c-46ac-8fb1-840653ac61c8")]
			get { return mInvert; }
			[global::OpenPCR.Migration("b6b0de9d-46e4-4a5e-84e8-55b16c288a5d")]
			set
			{
				if (mInvert == value) return;
				mInvert = value;
				mChanged = true;
			}
		}

		public override int minWidth
		{
			[global::OpenPCR.Migration("574c3dd1-4839-4f18-8bf4-db3e80faa4c4")]
			get
			{
				if (type != Type.Sliced && type != Type.Advanced) return base.minWidth;
				Vector4 b = border;
				float size = pixelSize;
				int width = global::OpenPCR.NativeNumeric.ToInt32(Math.Round(b.x * size + b.z * size));
				return Math.Max(base.minWidth, width + (width & 1));
			}
		}

		[global::OpenPCR.ImplicitMigration("75de3132-48c2-430a-a0d7-ebfef0133fb5")]
		public virtual float pixelSize => 1f;

		[global::OpenPCR.Migration("5012894d-1925-4f42-bfaa-5a9225f32d53")]
		protected UIBasicSprite()
		{
		}
	}
}
