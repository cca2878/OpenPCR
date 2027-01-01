using global::OpenPCR.Runtime.Api;
using System;
using System.Collections.Generic;

namespace OpenPCR.UICompat
{
	public class UIProgressBar : UIWidgetContainer
	{
		[global::OpenPCR.Migration("04d5228d-8dd7-43ee-b2fe-bd73eefdfb76")]
		public enum FillDirection
		{
			LeftToRight,
			RightToLeft,
			BottomToTop,
			TopToBottom
		}

		public static UIProgressBar current;
		public Transform thumb;
		[SerializeField]
		protected UIWidget mBG;
		[SerializeField]
		protected UIWidget mFG;
		[SerializeField]
		protected float mValue = 1f;
		[SerializeField]
		protected FillDirection mFill;
		[NonSerialized]
		protected bool mIsDirty;
		public int numberOfSteps;
		public List<EventDelegate> onChange = new List<EventDelegate>();

		public float value
		{
			[global::OpenPCR.Migration("e926bc55-e04b-4ec0-8e02-18694de2e56a")]
			get
			{
				if (numberOfSteps < 2) return mValue;
				float scale = numberOfSteps - 1;
				return MathF.Round(mValue * scale) / scale;
			}
			[global::OpenPCR.Migration("d02f7ecc-3b34-4ac4-a71e-e95cad93a9b0")]
			set
			{
				float amount = Mathf.Clamp01(value);
				if (mValue == amount) return;
				float previous = this.value;
				mValue = amount;
				if (previous == this.value) return;
				ForceUpdate();
				if (UITools.GetActive(this) && EventDelegate.IsValid(onChange))
				{
					current = this;
					EventDelegate.Execute(onChange);
					current = null;
				}
			}
		}

		[global::OpenPCR.Migration("3d28dd52-bfaa-4513-a57f-c1db8a7a1b49")]
		public UIProgressBar()
		{
		}

		public UIWidget foregroundWidget
		{
			[global::OpenPCR.Migration("d8b11e53-59af-4ef6-978f-f57a7a1ba135")]
			get { return mFG; }
			[global::OpenPCR.Migration("487316bf-7479-4678-9a47-37cd56924a21")]
			set
			{
				if (mFG == value) return;
				mFG = value;
				mIsDirty = true;
			}
		}

		[global::OpenPCR.ImplicitMigration("78628a90-e0f5-4d63-9f25-3308f80ac91b")]
		protected bool isHorizontal => (uint)mFill < 2;
		[global::OpenPCR.ImplicitMigration("7eb20d87-8ef1-42cc-b65b-10620bb9cc82")]
		protected bool isInverted => mFill == FillDirection.RightToLeft || mFill == FillDirection.TopToBottom;

		[global::OpenPCR.Migration("13f148c8-bbfc-41f9-a6d2-bff2cb6133ad")]
		public virtual void ForceUpdate()
		{
			mIsDirty = false;
			bool hide = false;
			if (mFG != null)
			{
				UIBasicSprite sprite = mFG as UIBasicSprite;
				bool horizontal = isHorizontal;
				if (sprite != null && sprite.type == UIBasicSprite.Type.Filled)
				{
					if (sprite.fillDirection == UIBasicSprite.FillDirection.Horizontal || sprite.fillDirection == UIBasicSprite.FillDirection.Vertical)
					{
						sprite.fillDirection = horizontal ? UIBasicSprite.FillDirection.Horizontal : UIBasicSprite.FillDirection.Vertical;
						sprite.invert = isInverted;
					}
					sprite.fillAmount = value;
				}
				else
				{
					bool inverted = isInverted;
					float amount = value;
					mFG.drawRegion = horizontal
						? new Vector4 { x = inverted ? 1f - amount : 0f, z = inverted ? 1f : amount, w = 1f }
						: new Vector4 { y = inverted ? 1f - amount : 0f, z = 1f, w = inverted ? 1f : amount };
					mFG.enabled = true;
					hide = value < 0.001f;
				}
			}

			if (thumb != null && (mFG != null || mBG != null))
				throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIProgressBar::ForceUpdate():System.Void");
			if (hide) mFG.enabled = false;
		}
	}
}
