using global::OpenPCR.UICompat;
using global::OpenPCR.Runtime.Api;
using System;

namespace OpenPCR.UICompat
{

	public class TweenPosition : UITweener
	{
		public Vector3 from;
		public Vector3 to;
		public bool worldSpace;

		private Transform mTrans;

		private UIRect mRect;

		public Transform cachedTransform
		{
			[global::OpenPCR.Migration("8840969a-681f-4037-b8e8-170499243e8d")]
			get
			{
				if (mTrans == null)
				{
					mTrans = base.transform;
				}
				return mTrans;
			}
		}

		[Obsolete("Use 'value' instead")]
		public Vector3 position
		{
			[global::OpenPCR.Migration("003f63e5-bf98-43a5-a0f9-6b38c8be910a")]
			get
			{
				return value;
			}
			[global::OpenPCR.Migration("a445da6c-b4a2-4d31-b8bb-0d3ef554f8c5")]
			set
			{
				this.value = value;
			}
		}

		public Vector3 value
		{
			[global::OpenPCR.Migration("db001570-c205-4db3-aa3c-3593af549434")]
			get
			{
				if (!worldSpace)
				{
					return cachedTransform.localPosition;
				}
				return cachedTransform.position;
			}
			[global::OpenPCR.Migration("0f5de7c5-82ef-4718-b488-7c0504d48dc2")]
			set
			{
				if (mRect == null || !mRect.isAnchored || worldSpace)
				{
					if (worldSpace)
					{
						cachedTransform.position = value;
					}
					else
					{
						cachedTransform.localPosition = value;
					}
				}
				else
				{
					value -= cachedTransform.localPosition;
					UIMath.MoveRect(mRect, value.x, value.y);
				}
			}
		}

		[global::OpenPCR.Migration("49de74f1-7069-4333-9710-1977be014a45")]
		private void Awake()
		{
			mRect = GetComponent<UIRect>();
		}

		[global::OpenPCR.Migration("ee00d7cf-7604-4c5a-aa24-ad773cafd6d8")]
		protected override void OnUpdate(float factor, bool isFinished)
		{
			value = from * (1f - factor) + to * factor;
		}
		[global::OpenPCR.Migration("5bd9faff-7788-4a08-919f-0be549c69f59")]
		public TweenPosition()
		{
		}
	}

}
