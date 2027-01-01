using global::OpenPCR.UICompat;
using global::OpenPCR.Runtime.Api;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace OpenPCR.UICompat
{

	[Serializable]
	[global::OpenPCR.ImplicitMigration("a285c925-07b2-4aa7-842c-45cc702220ca")]
	public class EventDelegate
	{
		private static int s_Hash = "EventDelegate".GetHashCode();

		[global::OpenPCR.Migration("2eac01db-38d3-48e4-a685-bb6d3c79d996")]
		public static EventDelegate Set(List<EventDelegate> list, Callback callback)
		{
			if (list == null)
				return null;
			EventDelegate ev = new EventDelegate(callback);
			list.Clear();
			list.Add(ev);
			return ev;
		}

		[global::OpenPCR.Migration("7d0415cb-b979-4a73-9529-cdd3ff4e8d86")]
		public static void Set(List<EventDelegate> list, EventDelegate del)
		{
			if (list != null)
			{
				list.Clear();
				list.Add(del);
			}
		}

		[Serializable]
		public class Parameter
		{
			public global::OpenPCR.Runtime.Api.Object obj;
			public string field;
			[NonSerialized]
			private object mValue;
			[NonSerialized]
			public Type expectedType = typeof(void);
			[NonSerialized]
			public bool cached;
			[NonSerialized]
			public PropertyInfo propInfo;
			[NonSerialized]
			public FieldInfo fieldInfo;
			public object value
			{
				[global::OpenPCR.Migration("e3a2430e-03be-4642-a18f-2897d5be83dc")]
				get
				{
					if (mValue != null)
					{
						return mValue;
					}

					if (!cached)
					{
						cached = true;
						fieldInfo = null;
						propInfo = null;
						if (obj != null && !string.IsNullOrEmpty(field))
						{
							Type type = obj.GetType();
							propInfo = type.GetProperty(field);
							if (propInfo == null)
							{
								fieldInfo = type.GetField(field);
							}
						}
					}

					if (propInfo != null)
					{
						return propInfo.GetValue(obj, null);
					}

					if (fieldInfo != null)
					{
						return fieldInfo.GetValue(obj);
					}

					if (obj != null)
					{
						return obj;
					}

					if (expectedType != null && expectedType.IsValueType)
					{
						return null;
					}

					return Convert.ChangeType(null, expectedType);
				}

				[global::OpenPCR.Migration("e3b8851a-4155-450c-8624-fa5d2c195d27")]
				set
				{
					mValue = value;
				}
			}

			public Type type
			{
				[global::OpenPCR.Migration("e225b352-4074-4d76-b08f-356255e9ff61")]
				get
				{
					if (mValue != null)
					{
						return mValue.GetType();
					}

					if (obj == null)
					{
						return typeof(void);
					}

					return obj.GetType();
				}
			}

			[global::OpenPCR.Migration("66f9051a-100a-4f97-8b10-f412e32342b4")]
			public Parameter(object val)
			{
				mValue = val;
			}

			[global::OpenPCR.Migration("651aeb78-67a6-4560-8ef3-4251da13bd75")]
			public Parameter()
			{
			}
		}

		[global::OpenPCR.Migration("c033c137-6142-49e8-88e0-63242b3aa475")]
		public delegate void Callback();
		[SerializeField]
		private MonoBehaviour mTarget;
		[SerializeField]
		private string mMethodName;
		[SerializeField]
		private Parameter[] mParameters;
		public bool oneShot;
		[NonSerialized]
		private Callback mCachedCallback;
		[NonSerialized]
		private bool mRawDelegate;
		[NonSerialized]
		private bool mCached;
		[NonSerialized]
		private MethodInfo mMethod;
		[NonSerialized]
		private ParameterInfo[] mParameterInfos;
		[NonSerialized]
		private object[] mArgs;
		public MonoBehaviour target
		{
			[global::OpenPCR.Migration("456fd615-26f1-448c-b2f9-a2ed0012e3cb")]
			get
			{
				return mTarget;
			}

			[global::OpenPCR.Migration("d9cc9e3b-3c99-477d-84c1-790448976300")]
			set
			{
				mTarget = value;
				mCachedCallback = null;
				mRawDelegate = false;
				mCached = false;
				mMethod = null;
				mParameterInfos = null;
				mParameters = null;
			}
		}

		public string methodName
		{
			[global::OpenPCR.Migration("50ab6716-8f96-4c14-aef7-6b59def95718")]
			get
			{
				return mMethodName;
			}

			[global::OpenPCR.Migration("e9f988cb-2a83-4af5-b1ee-8fbbf58f8608")]
			set
			{
				mMethodName = value;
				mCachedCallback = null;
				mRawDelegate = false;
				mCached = false;
				mMethod = null;
				mParameterInfos = null;
				mParameters = null;
			}
		}

		public Parameter[] parameters
		{
			[global::OpenPCR.Migration("469b27d1-89eb-4cb7-a637-3da243e72337")]
			get
			{
				if (!mCached)
					Cache();
				return mParameters;
			}
		}

		public bool isValid
		{
			[global::OpenPCR.Migration("b9661ff4-7b42-4118-aa71-2848742b3299")]
			get
			{
				if (!mCached)
				{
					Cache();
				}

				if (!mRawDelegate || mCachedCallback == null)
				{
					if (mTarget != null)
					{
						return !string.IsNullOrEmpty(mMethodName);
					}

					return false;
				}

				return true;
			}
		}

		[global::OpenPCR.Migration("8e6a9053-c44e-48b7-a0ea-3c7fa7d44d21")]
		public EventDelegate()
		{
		}

		[global::OpenPCR.Migration("27af74a5-3f51-46f0-976b-ac4425092272")]
		public EventDelegate(Callback call)
		{
			Set(call);
		}

		[global::OpenPCR.Migration("d960eec6-30a5-425c-88f6-297f950587f9")]
		public EventDelegate(MonoBehaviour target, string methodName)
		{
			Set(target, methodName);
		}

		[global::OpenPCR.Migration("d874a3ef-0957-4726-b448-92409765510a")]
		private static string GetMethodName(Callback callback)
		{
			return callback.Method.Name;
		}

		[global::OpenPCR.Migration("964f875c-a49a-4afa-82f2-2727dc585c63")]
		private static bool IsValid(Callback callback)
		{
			if (callback != null)
			{
				return callback.Method != null;
			}

			return false;
		}

		[global::OpenPCR.Migration("3512d942-e019-43e1-96a0-945c879a19be")]
		public override bool Equals(object obj)
		{
			if (obj == null)
			{
				return !isValid;
			}

			if (obj is Callback)
			{
				Callback callback = obj as Callback;
				if (callback.Equals(mCachedCallback))
				{
					return true;
				}

				MonoBehaviour monoBehaviour = callback.Target as MonoBehaviour;
				if (mTarget == monoBehaviour)
				{
					return string.Equals(mMethodName, GetMethodName(callback));
				}

				return false;
			}

			if (obj is EventDelegate)
			{
				EventDelegate eventDelegate = obj as EventDelegate;
				if (mTarget == eventDelegate.mTarget)
				{
					return string.Equals(mMethodName, eventDelegate.mMethodName);
				}

				return false;
			}

			return false;
		}

		[global::OpenPCR.Migration("6b8519ec-508c-4e59-986c-af77c52c5812")]
		public override int GetHashCode()
		{
			return s_Hash;
		}

		[global::OpenPCR.Migration("ebcac3c7-78a8-4a45-a635-d1b1bce22f95")]
		private void Set(Callback call)
		{
			Clear();
			if (call != null && IsValid(call))
			{
				mTarget = call.Target as MonoBehaviour;
				if (mTarget == null)
				{
					mRawDelegate = true;
					mCachedCallback = call;
					mMethodName = null;
				}
				else
				{
					mMethodName = GetMethodName(call);
					mRawDelegate = false;
				}
			}
		}

		[global::OpenPCR.Migration("67254f19-362e-4f73-adf4-fd0c80539654")]
		public void Set(MonoBehaviour target, string methodName)
		{
			Clear();
			mTarget = target;
			mMethodName = methodName;
		}

		[global::OpenPCR.Migration("eb13a466-7338-45e2-90ac-dbca8b0e3f2c")]
		private void Cache()
		{
			mCached = true;
			if (mRawDelegate || (mCachedCallback != null && !(mCachedCallback.Target as MonoBehaviour != mTarget) && !(GetMethodName(mCachedCallback) != mMethodName)) || !(mTarget != null) || string.IsNullOrEmpty(mMethodName))
			{
				return;
			}

			Type type = mTarget.GetType();
			mMethod = null;
			while (type != null)
			{
				try
				{
					mMethod = type.GetMethod(mMethodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					if (mMethod != null)
					{
						break;
					}
				}
				catch (Exception)
				{
				}

				type = type.BaseType;
			}

			if (mMethod == null || mMethod.ReturnType != typeof(void))
			{
				return;
			}

			mParameterInfos = mMethod.GetParameters();
			if (mParameterInfos.Length == 0)
			{
				mCachedCallback = (Callback)Delegate.CreateDelegate(typeof(Callback), mTarget, mMethodName);
				mArgs = null;
				mParameters = null;
				return;
			}

			mCachedCallback = null;
			if (mParameters == null || mParameters.Length != mParameterInfos.Length)
			{
				mParameters = new Parameter[mParameterInfos.Length];
				int i = 0;
				for (int num = mParameters.Length; i < num; i++)
				{
					mParameters[i] = new Parameter();
				}
			}

			int j = 0;
			for (int num2 = mParameters.Length; j < num2; j++)
			{
				mParameters[j].expectedType = mParameterInfos[j].ParameterType;
			}
		}

		[global::OpenPCR.Migration("de27001c-63bf-43dd-b7c3-8aa3a8ff34bc")]
		public bool Execute()
		{
			if (!mCached)
			{
				Cache();
			}

			if (mCachedCallback != null)
			{
				mCachedCallback();
				return true;
			}

			if (mMethod != null)
			{
				if (mParameters == null || mParameters.Length == 0)
				{
					mMethod.Invoke(mTarget, null);
				}
				else
				{
					if (mArgs == null || mArgs.Length != mParameters.Length)
					{
						mArgs = new object[mParameters.Length];
					}

					int i = 0;
					for (int num = mParameters.Length; i < num; i++)
					{
						mArgs[i] = mParameters[i].value;
					}

					try
					{
						mMethod.Invoke(mTarget, mArgs);
					}
					catch (ArgumentException ex)
					{
						string text = "Error calling ";
						text = ((!(mTarget == null)) ? string.Concat(text, mTarget.GetType(), ".", mMethod.Name) : (text + mMethod.Name));
						text = text + ": " + ex.Message;
						text += "\n  Expected: ";
						if (mParameterInfos.Length == 0)
						{
							text += "no arguments";
						}
						else
						{
							text += mParameterInfos[0];
							for (int j = 1; j < mParameterInfos.Length; j++)
							{
								text = text + ", " + mParameterInfos[j].ParameterType;
							}
						}

						text += "\n  Received: ";
						if (mParameters.Length == 0)
						{
							text += "no arguments";
						}
						else
						{
							text += mParameters[0].type;
							for (int k = 1; k < mParameters.Length; k++)
							{
								text = text + ", " + mParameters[k].type;
							}
						}

						text += "\n";
					}

					int l = 0;
					for (int num2 = mArgs.Length; l < num2; l++)
					{
						if (mParameterInfos[l].IsIn || mParameterInfos[l].IsOut)
						{
							mParameters[l].value = mArgs[l];
						}

						mArgs[l] = null;
					}
				}

				return true;
			}

			return false;
		}

		[global::OpenPCR.Migration("19a424f2-f5ed-422a-8b20-d83dc196c90c")]
		public void Clear()
		{
			mTarget = null;
			mMethodName = null;
			mRawDelegate = false;
			mCachedCallback = null;
			mParameters = null;
			mCached = false;
			mMethod = null;
			mParameterInfos = null;
			mArgs = null;
		}

		[global::OpenPCR.Migration("7c83ebc6-c097-4336-b0e0-1e65974a1b97")]
		public static bool IsValid(List<EventDelegate> list)
		{
			if (list == null) return false;
			for (int i = 0, count = list.Count; i < count; i++)
			{
				EventDelegate ev = list[i];
				if (ev != null && ev.isValid) return true;
			}
			return false;
		}

		[global::OpenPCR.Migration("940b2642-c369-4d46-9619-e68dcef480d6")]
		public static void Execute(List<EventDelegate> list)
		{
			if (list == null)
			{
				return;
			}

			int num = 0;
			while (num < list.Count)
			{
				EventDelegate eventDelegate = list[num];
				if (eventDelegate != null)
				{
					eventDelegate.Execute();

					if (num >= list.Count)
					{
						break;
					}

					if (list[num] != eventDelegate)
					{
						continue;
					}

					if (eventDelegate.oneShot)
					{
						list.RemoveAt(num);
						continue;
					}
				}

				num++;
			}
		}

		[global::OpenPCR.Migration("85e7a8a9-a5f8-43a1-9ffa-cc8b9e4ebdf8")]
		public static EventDelegate Add(List<EventDelegate> list, Callback callback, bool oneShot)
		{
			if (list != null)
			{
				int i = 0;
				for (int count = list.Count; i < count; i++)
				{
					EventDelegate eventDelegate = list[i];
					if (eventDelegate != null && eventDelegate.Equals(callback))
					{
						return eventDelegate;
					}
				}

				EventDelegate eventDelegate2 = new EventDelegate(callback);
				eventDelegate2.oneShot = oneShot;
				list.Add(eventDelegate2);
				return eventDelegate2;
			}

			return null;
		}

		[global::OpenPCR.Migration("f6543587-071f-4256-8d60-e032a4ece5da")]
		public static void Add(List<EventDelegate> list, EventDelegate ev, bool oneShot)
		{
			if (ev.mRawDelegate || ev.target == null || string.IsNullOrEmpty(ev.methodName))
			{
				Add(list, ev.mCachedCallback, oneShot);
			}
			else
			{
				if (list == null)
				{
					return;
				}

				int i = 0;
				for (int count = list.Count; i < count; i++)
				{
					EventDelegate eventDelegate = list[i];
					if (eventDelegate != null && eventDelegate.Equals(ev))
					{
						return;
					}
				}

				EventDelegate eventDelegate2 = new EventDelegate(ev.target, ev.methodName);
				eventDelegate2.oneShot = oneShot;
				if (ev.mParameters != null && ev.mParameters.Length != 0)
				{
					eventDelegate2.mParameters = new Parameter[ev.mParameters.Length];
					for (int j = 0; j < ev.mParameters.Length; j++)
					{
						eventDelegate2.mParameters[j] = ev.mParameters[j];
					}
				}

				list.Add(eventDelegate2);
			}
		}
	}

}
