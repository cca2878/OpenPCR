using global::OpenPCR.UICompat;
using global::OpenPCR.Runtime.Api;
using System;

namespace OpenPCR.UICompat
{

	public abstract class UIRect : MonoBehaviour
	{
		public abstract float alpha { get; set; }
		[global::OpenPCR.Migration("4a22974c-dfff-47f1-935f-8060f84ff939")]
		[Serializable]
		public class AnchorPoint
		{
			public Transform target;
			public float relative;
			public int absolute;

		}

		[global::OpenPCR.Migration("9178028d-7cae-4b2c-b670-8fb702f84157")]
		public enum AnchorUpdate
		{
			OnEnable,
			OnUpdate,
			OnStart
		}

		public AnchorPoint leftAnchor;
		public AnchorPoint rightAnchor;
		public AnchorPoint bottomAnchor;
		public AnchorPoint topAnchor;
		public AnchorUpdate updateAnchors;
		[NonSerialized]
		protected Transform mTrans;
		[NonSerialized]
		protected BetterList<UIRect> mChildren;
		[NonSerialized]
		protected bool mChanged;
		[NonSerialized]
		public float finalAlpha;

		[global::OpenPCR.Migration("a4cd8ce9-772c-408c-96e0-4a9ea9bb2a23")]
		protected UIRect()
		{
			leftAnchor = new AnchorPoint();
			rightAnchor = new AnchorPoint { relative = 1f };
			bottomAnchor = new AnchorPoint();
			topAnchor = new AnchorPoint { relative = 1f };
			updateAnchors = AnchorUpdate.OnUpdate;
			mChildren = new BetterList<UIRect>();
			mChanged = true;
			mUpdateAnchors = true;
			mUpdateFrame = -1;
			finalAlpha = 1f;
		}

		[global::System.NonSerialized]
		private bool mUpdateAnchors;
		[global::System.NonSerialized]
		private int mUpdateFrame;
		public Transform cachedTransform
		{
			[global::OpenPCR.Migration("d8d8cafd-2736-4f0e-b6cb-9b5415e425a1")]
			get { if (mTrans == null) mTrans = transform; return mTrans; }
		}
		[global::OpenPCR.ImplicitMigration("2e83bad2-5215-45d9-876f-b3f9362f675d")]
		public virtual bool isAnchoredHorizontally => leftAnchor.target || rightAnchor.target;

		[global::OpenPCR.ImplicitMigration("9b3523b4-4242-4717-b800-0e1bc9e49b9a")]
		public virtual bool canBeAnchored => true;
		[global::OpenPCR.ImplicitMigration("6336ec8d-5bc7-4f54-bf5b-916572390581")]
		public bool isAnchored => (leftAnchor.target || rightAnchor.target || topAnchor.target || bottomAnchor.target) && canBeAnchored;
		[global::OpenPCR.Migration("0b0fb5af-7df1-4354-a8da-df6fc28d2764")]
		public virtual void Invalidate(bool includeChildren)
		{
			mChanged = true;
			if (includeChildren)
			{
				for (int i = 0; i < mChildren.size; i++)
					mChildren.buffer[i].Invalidate(true);
			}
		}

		[global::OpenPCR.Migration("7598f58a-371a-4945-b3a6-8879f41d6487")]
		public void UpdateAnchors()
		{
			if (!isAnchored) return;
			mUpdateFrame = -1;
			mUpdateAnchors = true;
			UpdateAnchorsInternal(Time.frameCount);
		}
		[global::OpenPCR.Migration("7fd676ed-1ca2-4acd-8d53-801db289d15d")]
		protected void UpdateAnchorsInternal(int frame)
		{
			mUpdateFrame = frame;
			mUpdateAnchors = false;
			if (leftAnchor.target || bottomAnchor.target || rightAnchor.target || topAnchor.target)
				throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIRect::UpdateAnchorsInternal(System.Int32):System.Void");
		}
	}

}
