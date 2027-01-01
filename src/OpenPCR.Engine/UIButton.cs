using global::OpenPCR.Runtime.Api;
using System;
using System.Collections.Generic;

namespace OpenPCR.UICompat
{
	public class UIButton : UIButtonColor
	{
		public string hoverSprite;
		public string pressedSprite;
		public string disabledSprite;
		public Sprite hoverSprite2D;
		public Sprite pressedSprite2D;
		public Sprite disabledSprite2D;
		public bool pixelSnap;
		protected List<EventDelegate> onClick = new List<EventDelegate>();
		[NonSerialized]
		private UISprite mSprite;
		[NonSerialized]
		private UI2DSprite mSprite2D;
		[NonSerialized]
		private string mNormalSprite;
		[NonSerialized]
		private Sprite mNormalSprite2D;

		public override bool isEnabled
		{
			[global::OpenPCR.Migration("27aa0bc8-c19b-4596-8c2e-fbd081242791")]
			get
			{
				if (!enabled) return false;
				Collider collider = gameObject.GetComponent<Collider>();
				if (collider && collider.enabled) return true;
				Collider2D collider2D = GetComponent<Collider2D>();
				return collider2D && collider2D.enabled;
			}
			[global::OpenPCR.Migration("e5d1cde5-c0c8-41b5-be4a-64438c46fb25")]
			set
			{
				if (isEnabled == value) return;
				Collider collider = gameObject.GetComponent<Collider>();
				if (collider != null)
				{
					collider.enabled = value;
				}
				else
				{
					Collider2D collider2D = GetComponent<Collider2D>();
					if (collider2D == null)
					{
						enabled = value;
						return;
					}
					collider2D.enabled = value;
				}
				UIButton[] buttons = GetComponents<UIButton>();
				for (int i = 0; i < buttons.Length; i++)
					buttons[i].SetState(value ? State.Normal : State.Disabled, false);
			}
		}

		[global::OpenPCR.Migration("2c3e0e19-b04d-433a-9ece-e7d5ca752a58")]
		public virtual void SetOnClickDelegate(MonoBehaviour _trgIns, Action _func)
		{
			EventDelegate.Set(onClick, createEventDelegate(_trgIns, _func.Method.Name, new object[0]));
		}

		[global::OpenPCR.Migration("ecdebb80-bce3-492b-8560-59062518b19c")]
		public UIButton()
		{
		}

		[global::OpenPCR.Migration("11ee6657-0bf4-4e88-bb54-900958705a78")]
		protected override void OnInit()
		{
			base.OnInit();
			mSprite = mWidget as UISprite;
			mSprite2D = mWidget as UI2DSprite;
			if (mSprite != null) mNormalSprite = mSprite.spriteName;
			if (mSprite2D != null) mNormalSprite2D = mSprite2D.sprite2D;
		}

		[global::OpenPCR.Migration("11ae81ac-553e-4795-945f-77d485ac4bf3")]
		protected EventDelegate createEventDelegate(MonoBehaviour trgIns, string trgMethodsName, params object[] trgArguments)
		{
			EventDelegate result = new EventDelegate(trgIns, trgMethodsName);
			for (int i = 0; i < trgArguments.Length; i++)
				result.parameters[i] = new EventDelegate.Parameter(trgArguments[i]);
			return result;
		}

		[global::OpenPCR.Migration("7be69c2e-1fb7-44e2-b5dc-3e31ac72a034")]
		public override void SetState(State state, bool immediate)
		{
			base.SetState(state, immediate);
			if (mSprite != null)
			{
				switch (state)
				{
					case State.Normal: SetSprite(mNormalSprite); break;
					case State.Hover: SetSprite(string.IsNullOrEmpty(hoverSprite) ? mNormalSprite : hoverSprite); break;
					case State.Pressed: SetSprite(pressedSprite); break;
					case State.Disabled: SetSprite(disabledSprite); break;
				}
			}
			else if (mSprite2D != null)
			{
				switch (state)
				{
					case State.Normal: SetSprite(mNormalSprite2D); break;
					case State.Hover: SetSprite(hoverSprite2D == null ? mNormalSprite2D : hoverSprite2D); break;
					case State.Pressed: SetSprite(pressedSprite2D); break;
					case State.Disabled: SetSprite(disabledSprite2D); break;
				}
			}
		}

		[global::OpenPCR.Migration("f82f5094-c962-4d93-aeb1-5e9d38fbc7b7")]
		protected void SetSprite(string sp)
		{
			if (mSprite == null || string.IsNullOrEmpty(sp) || mSprite.spriteName == sp) return;
			mSprite.spriteName = sp;
			if (pixelSnap)
				throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIButton::SetSprite(System.String):System.Void");
		}

		[global::OpenPCR.Migration("45879b2d-5591-49b7-81bb-1250c51dfa0b")]
		protected void SetSprite(Sprite sp)
		{
			if (sp == null || mSprite2D == null || mSprite2D.sprite2D == sp) return;
			mSprite2D.sprite2D = sp;
			if (pixelSnap)
				throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.UICompat.UIButton::SetSprite(OpenPCR.Runtime.Api.Sprite):System.Void");
		}
	}
}
