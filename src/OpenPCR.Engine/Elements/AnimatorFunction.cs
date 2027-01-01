using global::OpenPCR.UICompat;
using global::OpenPCR.Runtime.Api;
using System;
using System.Collections.Generic;
using Common;
using global::OpenPCR.AudioStubs;
using global::OpenPCR.Foundation;
using global::OpenPCR.Foundation.Audio;

namespace Elements
{
	public class AnimatorFunction : MonoBehaviour
	{
		[SerializeField] private Animator animator;
		[SerializeField] private UIPanel panel;
		protected List<Action> callback = new List<Action>();
		protected Queue<Action<float>> callbackArgEvent = new Queue<Action<float>>();
		protected bool isFirstFrame;
		protected Action callbackEndEvent;

		public Animator Animator { [global::OpenPCR.Migration("f971224c-5e0f-4856-84a6-04b59208d98a")] get { return animator; } }



		[global::OpenPCR.Migration("b6d89556-cc1b-4580-96c8-613e454fc346")]
		public void Init()
		{
			callback.Clear();
			callbackArgEvent.Clear();
			callbackEndEvent = null;
		}

		[global::OpenPCR.Migration("6e3f5e61-84a2-4ca0-a713-5373e17ef34c")]
		public void Init(Action _callback, int _sortingOrder = 0, Action _endAction = null)
		{
			Init();
			Add(_callback);
			callbackEndEvent = _endAction;
			if ((global::OpenPCR.Runtime.Api.Object)panel != null && _sortingOrder != 0)
			{
				panel.sortingOrder = _sortingOrder;
			}
		}

		[global::OpenPCR.Migration("47d37511-ef2e-47d4-8a25-6ff12369d76b")]
		public void Add(Action _callback)
		{
			if (_callback != null)
			{
				callback.Add(_callback);
			}
		}

		[global::OpenPCR.Migration("681f06c4-30bd-4350-8adb-9dfc75a07054")]
		private void Update()
		{
			if (callbackEndEvent != null && !isFirstFrame)
			{
				AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
				if (state.normalizedTime >= 1f)
				{
					callbackEndEvent.Call();
					callbackEndEvent = null;
				}
			}
			isFirstFrame = false;
		}
	}
}
