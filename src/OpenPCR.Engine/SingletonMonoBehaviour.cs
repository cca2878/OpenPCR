using global::OpenPCR.Runtime.Api;
using Common;

public abstract class SingletonMonoBehaviour<T> : MonoBehaviour, IDestroyInstance where T : MonoBehaviour, IDestroyInstance
{
	public static T Instance { get; private set; }

	[global::OpenPCR.Migration("a8e8a16f-92e9-435e-84cc-129ea5280dc3")]
	protected SingletonMonoBehaviour()
	{
	}

	[global::OpenPCR.Migration("4fec48d8-cc23-4509-ae62-7612ef6786e3")]
	protected virtual void Awake()
	{
		if ((Object)(object)Instance == null)
		{
			Instance = GetComponent<T>();
			SingletonManager.OnCreateinstance(Instance);
		}
		OnAwake();
	}

	[global::OpenPCR.Migration("c536d91f-d7ff-4a39-9119-aaf82e1faeda")]
	protected virtual void OnAwake()
	{
	}

	[global::OpenPCR.Migration("effbe5ad-cc27-4492-8005-014434b6a7dc")]
	public void DestroyInstance()
	{
		Instance = default(T);
	}
}
