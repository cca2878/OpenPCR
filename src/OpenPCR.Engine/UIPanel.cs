using global::OpenPCR.Runtime.Api;
using System;
using System.Collections.Generic;

namespace OpenPCR.UICompat
{
	public class UIPanel : UIRect
	{
		public bool showInPanelTool = true;
		public bool cullWhileDragging = true;
		public bool softBorderPadding = true;
		public int startingRenderQueue = 3000;
		[NonSerialized]
		public List<UIWidget> widgets = new List<UIWidget>();
		[NonSerialized]
		public List<UIDrawCall> drawCalls = new List<UIDrawCall>();
		[NonSerialized]
		public Matrix4x4 worldToLocal = new Matrix4x4 { m00 = 1f, m11 = 1f, m22 = 1f, m33 = 1f };
		[NonSerialized]
		public Vector4 drawCallClipRange = new Vector4 { z = 1f, w = 1f };
		[SerializeField]
		private float mAlpha = 1f;
		[SerializeField]
		private Vector4 mClipRange = new Vector4 { z = 300f, w = 200f };
		[SerializeField]
		private Vector2 mClipSoftness = new Vector2(4f, 4f);
		[SerializeField]
		private int mSortingOrder;
		[NonSerialized]
		private bool mResized;
		[NonSerialized]
		private Vector2 mClipOffset;
		[NonSerialized]
		private int mMatrixFrame = -1;
		[NonSerialized]
		private int mAlphaFrameID;
		[NonSerialized]
		private int mLayer = -1;
		[NonSerialized]
		private Vector2 mMin;
		[NonSerialized]
		private Vector2 mMax;

		public override float alpha
		{
			[global::OpenPCR.Migration("70909cc2-2145-4565-b27b-69ec7211d60a")]
			get { return mAlpha; }
			[global::OpenPCR.Migration("a03cf9d8-49fc-4c50-8142-1a2efa0dee44")]
			set
			{
				float opacity = Mathf.Clamp01(value);
				if (mAlpha == opacity) return;
				mAlphaFrameID = -1;
				mResized = true;
				mAlpha = opacity;
				SetDirty();
			}
		}

		public int sortingOrder
		{
			[global::OpenPCR.Migration("245d33a8-8551-46d6-be94-51660c7d94c6")]
			get { return mSortingOrder; }
			[global::OpenPCR.Migration("5a7099d2-174f-45de-b360-69283de66f54")]
			set
			{
				if (mSortingOrder == value) return;
				mSortingOrder = value;
				throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIPanel::set_sortingOrder(System.Int32):System.Void");
			}
		}

		[global::OpenPCR.Migration("3009bbeb-0e4e-489a-871a-b5a3110053c0")]
		public UIPanel()
		{
		}

		[global::OpenPCR.Migration("8e8b4aab-9726-46b4-a04e-00075aa05422")]
		public void SetDirty()
		{
			for (int i = 0, count = drawCalls.Count; i < count; i++)
				drawCalls[i].isDirty = true;
			Invalidate(true);
		}

		[global::OpenPCR.Migration("3740bcb0-abb9-4da4-98fb-608bbdc92fe0")]
		public override void Invalidate(bool includeChildren)
		{
			mAlphaFrameID = -1;
			base.Invalidate(includeChildren);
		}
	}
}
