using global::OpenPCR.Foundation;
using global::OpenPCR.Runtime.Api;
using System;
using Common;

namespace OpenPCR.Foundation
{
	[global::OpenPCR.ImplicitMigration("cff6fcb0-36c2-4314-80c8-7c3e13f78140")]
	public class QualityManager : MonoBehaviour, IManager
	{
		[global::OpenPCR.Migration("89ffb9c6-8064-48f1-a9fb-9629843977b6")]
		public enum GPUQualityLevel
		{
			Level_1,
			Level_2,
			Level_3,
			Level_4
		}

		[global::OpenPCR.Migration("a5bb8d8f-6487-4b70-8012-569323e44a9e")]
		public enum IOQualityLevel
		{
			None = 0,
			Level_1 = 1,
			Level_2 = 2
		}

		private static IOQualityLevel _ioQualityLevel;
		private static int _maxDownloadFrameRate;
		private static int _maxLoadFrameRate;
		private static bool _isVoiceDataAvailable;
		private static bool _isFirstInit;
		private static Vector2 _bufferDeviceResolution;
		[global::OpenPCR.Migration("f1e0a91d-f6fb-4e34-9946-8b6207c59500")]
		static QualityManager()
		{
			_ioQualityLevel = IOQualityLevel.None;
			_maxDownloadFrameRate = 60;
			_maxLoadFrameRate = 60;
			_isVoiceDataAvailable = true;
			_isFirstInit = true;
			_bufferDeviceResolution = Vector2.zero;
		}

		[global::OpenPCR.Migration("e66d6e76-2078-427f-9080-c3df6d619c32")]
		public static bool GetVoiceDataAvailable() => _isVoiceDataAvailable;
		private GPUQualityLevel _gpuQualityLevel;
		private Vector2 _deviceResolution = Vector2.zero;
		private Vector2 _gameResolution = Vector2.zero;
		private int _defaultFrameRate = 60;
		public bool isFullScreen = true;
		private float _LowScreenRatio = 1f;
		private readonly float _lowMemoryAmount = 512f;



		[global::OpenPCR.Migration("6e0a6ebf-9e06-4801-8478-b271a3383279")]
		public static GPUQualityLevel GetGPUQualityLevel()
		{
			if (Toolbox.QualityManager == null)
				return GPUQualityLevel.Level_1;
			return Toolbox.QualityManager._gpuQualityLevel;
		}
	}
}
