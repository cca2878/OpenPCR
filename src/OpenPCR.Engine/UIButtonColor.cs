using global::OpenPCR.Runtime.Api;
using System;

namespace OpenPCR.UICompat
{

	public class UIButtonColor : UIWidgetContainer
	{
		[global::OpenPCR.Migration("5ff0fe93-f8c8-404a-9306-63a20426bcf4")]
		public enum State
		{
			Normal,
			Hover,
			Pressed,
			Disabled
		}

		public GameObject tweenTarget;
		public Color hover = new Color(0.88235295f, 0.78431374f, 0.5882353f, 1f);
		public Color pressed = new Color(0.7176471f, 0.6392157f, 0.48235294f, 1f);
		public Color disabledColor = new Color(0.5f, 0.5f, 0.5f, 1f);
		public float duration = 0.2f;
		[NonSerialized]
		protected Color mStartingColor;
		[NonSerialized]
		protected Color mDefaultColor;
		[NonSerialized]
		protected bool mInitDone;
		[NonSerialized]
		protected UIWidget mWidget;
		[NonSerialized]
		protected State mState;

		public virtual bool isEnabled
		{
			[global::OpenPCR.Migration("52767c2a-14cc-49f5-ae36-9028ff31fcfd")]
			get { return enabled; }
			[global::OpenPCR.Migration("2e45f118-2b5b-4d85-b270-7753b4109a1c")]
			set { enabled = value; }
		}

		[global::OpenPCR.Migration("a64918eb-f62c-40d9-8ed8-3e4cc5ff5186")]
		protected virtual void OnInit()
		{
			mInitDone = true;
			if (tweenTarget == null) tweenTarget = gameObject;
			if (tweenTarget != null)
			{
				mWidget = tweenTarget.GetComponent<UIWidget>();
				if (mWidget != null)
				{
					mDefaultColor = mWidget.color;
					mStartingColor = mDefaultColor;
					return;
				}
				if (tweenTarget.GetComponent<Renderer>() != null)
					throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIButtonColor::OnInit():System.Void");
				Light light = tweenTarget.GetComponent<Light>();
				if (light != null)
				{
					mDefaultColor = light.color;
					mStartingColor = mDefaultColor;
					return;
				}
				tweenTarget = null;
				mInitDone = false;
			}
		}

		[global::OpenPCR.Migration("eb1ad4c2-3680-4fab-a117-ac02362b238f")]
		public virtual void SetState(State state, bool instant)
		{
			if (!mInitDone)
			{
				mInitDone = true;
				OnInit();
			}
			if (mState != state)
			{
				mState = state;
				UpdateColor(instant);
			}
		}

		[global::OpenPCR.Migration("1d8a9e6f-a31f-4f22-9d8a-8a7bf08b5aa9")]
		public void UpdateColor(bool instant)
		{
			if (tweenTarget != null)
				throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIButtonColor::UpdateColor(System.Boolean):System.Void");
		}

		[global::OpenPCR.Migration("9e17cd3d-f397-4624-a114-2006392918ad")]
		public UIButtonColor()
		{
		}
	}
}
