using System.Runtime.InteropServices;
using global::OpenPCR.AudioStubs;

namespace OpenPCR.Foundation.Audio
{
	[StructLayout(LayoutKind.Sequential, Size = 48)]
	public struct AudioPlayback
	{
		private AudioAtomExPlayback criAtomExPlayback;

		[global::OpenPCR.ImplicitMigration("8c0312e3-9eb8-45f2-8476-0c596b638934")]
		public uint PlaybackId => criAtomExPlayback.id;

		public bool IsError { get; private set; }

		public SoundGroup SoundGroup { get; private set; }

		public bool Is3dSound { get; private set; }

		public int AtomSourceListIndex { get; private set; }

		public string CueSheetName { get; private set; }

		public string CueName { get; private set; }

		public int CueId { get; private set; }

		[global::OpenPCR.Migration("e9ff3698-c20e-48da-bb12-60e9eae42c51")]
		public AudioPlayback(AudioAtomExPlayback playback, bool isError, SoundGroup soundGroup, bool is3dSound, int atomSourceListIndex, string cueSheetName, string cueName, int cueId)
		{
			criAtomExPlayback = playback;
			IsError = isError;
			SoundGroup = soundGroup;
			Is3dSound = is3dSound;
			AtomSourceListIndex = atomSourceListIndex;
			CueSheetName = cueSheetName;
			CueName = cueName;
			CueId = cueId;
		}

		[global::OpenPCR.Migration("4c9160d9-692c-4eb9-96bf-c867a6ae8938")]
		public static AudioPlayback Error(SoundGroup soundGroup)
		{
			return new AudioPlayback(default, true, soundGroup, false, -1, string.Empty, string.Empty, -1);
		}
	}
}
