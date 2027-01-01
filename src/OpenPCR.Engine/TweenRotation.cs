using global::OpenPCR.Runtime.Api;

namespace OpenPCR.UICompat
{
	public class TweenRotation : UITweener
	{
		public Vector3 from;
		public Vector3 to;
		public bool quaternionLerp;

		private Transform mTrans;

		public Transform cachedTransform
		{
			[global::OpenPCR.Migration("85ad85d7-3f9c-4008-a651-23bcb5c6a7c4")]
			get
			{
				if (mTrans == null) mTrans = transform;
				return mTrans;
			}
		}

		public Quaternion value
		{
			[global::OpenPCR.Migration("898eb6c1-a0c6-4dca-b58f-ee96b14ace0b")]
			get { return cachedTransform.localRotation; }
			[global::OpenPCR.Migration("af45773c-1a3d-43ae-928b-9263c62d86ee")]
			set { cachedTransform.localRotation = value; }
		}

		[global::OpenPCR.Migration("f5152bab-7010-4924-8a04-a8969d5ee19b")]
		protected override void OnUpdate(float factor, bool isFinished)
		{
			value = quaternionLerp
				? Quaternion.Slerp(Quaternion.Euler(from), Quaternion.Euler(to), factor)
				: Quaternion.Euler(Vector3.Lerp(from, to, factor));
		}

		[global::OpenPCR.Migration("9a58e5be-0b3d-4554-af60-3c91d8f3c9d4")]
		public TweenRotation()
		{
		}
	}
}
