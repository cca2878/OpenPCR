using System;
using System.Collections.Generic;
using global::OpenPCR.Runtime.Api;

namespace OpenPCR.Foundation.Audio
{
	public class AudioManager : MonoBehaviour, IManager
	{
		private Dictionary<SoundGroup, AudioControllerBase> audioCtrlDict = new Dictionary<SoundGroup, AudioControllerBase>();

		[global::OpenPCR.Migration("872adda5-b30e-4bd9-9d2a-c227870cfa86")]
		public AudioManager()
		{
		}

		[global::OpenPCR.Migration("d258441f-cf52-4660-a5d9-2a2b0ac8fb55")]
		public void Stop(SoundGroup group, int index, float fadeOutTime = 0f, Action stoppedCallback = null)
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.Audio.AudioManager::Stop(OpenPCR.Foundation.Audio.SoundGroup,System.Int32,System.Single,System.Action):System.Void");
		}

		[global::OpenPCR.Migration("e482145b-5eb3-4b2e-b534-fc51f439d2a4")]
		public AudioPlayback Play(SoundGroup group, string cueSheetName, string cueName, bool isLoop = false, float startTime = 0f, float volume = 1f, Action stoppedCallback = null, bool isSameBgmPlay = false, int additionalVoicePriority = 0)
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.Audio.AudioManager::Play(OpenPCR.Foundation.Audio.SoundGroup,System.String,System.String,System.Boolean,System.Single,System.Single,System.Action,System.Boolean,System.Int32):OpenPCR.Foundation.Audio.AudioPlayback");
		}

		[global::OpenPCR.Migration("52edbe94-da48-44d6-9e3a-727bd5a70cac")]
		public AudioPlayback PlayCrossFade(SoundGroup group, string cueSheetName, string cueName, bool isLoop = false, float fadeOutTime = 0f, float fadeInTime = 0f, float offsetTime = 0f)
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.Audio.AudioManager::PlayCrossFade(OpenPCR.Foundation.Audio.SoundGroup,System.String,System.String,System.Boolean,System.Single,System.Single,System.Single):OpenPCR.Foundation.Audio.AudioPlayback");
		}

		[global::OpenPCR.Migration("3368494a-3109-48f2-a1b0-34a0c5199ffb")]
		public void Enable3dListener(bool isEnable)
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.Audio.AudioManager::Enable3dListener(System.Boolean):System.Void");
		}

		[global::OpenPCR.Migration("a53459e8-93b9-4ccc-ad65-98c1d9057aa4")]
		public void Set3dListenerPos(Vector3 listenerPos)
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.Audio.AudioManager::Set3dListenerPos(OpenPCR.Runtime.Api.Vector3):System.Void");
		}
	}
}
