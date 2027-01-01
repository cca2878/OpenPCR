using global::OpenPCR.AudioStubs;
using global::OpenPCR.Runtime.Api;

namespace OpenPCR.AudioStubs
{

	public unsafe class @AudioAtomSource : global::OpenPCR.AudioStubs.AudioAtomSourceBase
	{


		[global::OpenPCR.Migration("73d78d4c-7325-4478-b9ed-30fd7fa54dd7")]
		public @AudioAtomSource() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AudioStubs.AudioAtomSource::.ctor()"); }


		[global::OpenPCR.Migration("59604c2a-9d79-40f5-870a-24f86991a384")]
		public override global::OpenPCR.AudioStubs.AudioAtomExPlayback @Play() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AudioStubs.AudioAtomSource::Play():OpenPCR.AudioStubs.AudioAtomExPlayback"); }


		[global::OpenPCR.Migration("36bdb403-efe5-49cf-b1b7-dd427fb10527")]
		protected override global::OpenPCR.AudioStubs.AudioAtomExAcb @GetAcb() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AudioStubs.AudioAtomSource::GetAcb():OpenPCR.AudioStubs.AudioAtomExAcb"); }


		[global::OpenPCR.Migration("62ac11be-3bcf-424c-9bdb-ec31fd883720")]
		protected override void @PlayOnStart() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AudioStubs.AudioAtomSource::PlayOnStart():System.Void"); }
	}

}
namespace OpenPCR.AudioStubs
{

	public unsafe class @AudioAtomExAcb : global::OpenPCR.AudioStubs.AudioDisposable
	{


		[global::OpenPCR.Migration("00239d38-c1b9-45dd-9daa-1665683d3f2b")]
		internal @AudioAtomExAcb(nint @handle, global::System.Runtime.InteropServices.GCHandle? @dataHandle) { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AudioStubs.AudioAtomExAcb::.ctor(System.IntPtr,System.Nullable`1<System.Runtime.InteropServices.GCHandle>)"); }


		[global::OpenPCR.Migration("87b51137-ed8a-43e4-bcb4-c8f4b6231f65")]
		public override void @Dispose() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AudioStubs.AudioAtomExAcb::Dispose():System.Void"); }
	}
}
namespace OpenPCR.AudioStubs
{

	public unsafe struct @AudioAtomExPlayback
	{

		public const uint @invalidId = 4294967295u;

		[global::OpenPCR.ImplicitMigration("224f7e6d-3519-4c89-8bf1-401a9c82e5e0")]
		[global::OpenPCR.ImplicitMigration("abf7769c-b0ef-4b60-8c08-cf8aebdd00f4")]
		public uint id { get; private set; }

		[global::OpenPCR.Migration("f246d588-6023-4ddf-9c0e-b810a0e843b3")]
		public @AudioAtomExPlayback(uint @id) { this.id = id; }
	}
}
namespace OpenPCR.AudioStubs
{

	public unsafe abstract class @AudioAtomSourceBase : global::OpenPCR.AudioStubs.AudioMonoBehaviour
	{


		[global::OpenPCR.Migration("2d301c5b-e863-4aac-814a-cae4bb1bf31b")]
		protected @AudioAtomSourceBase() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AudioStubs.AudioAtomSourceBase::.ctor()"); }


		[global::OpenPCR.Migration("334de889-a071-4e31-8ff2-aed11c1c2a65")]
		public override void @CriInternalUpdate() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AudioStubs.AudioAtomSourceBase::CriInternalUpdate():System.Void"); }


		[global::OpenPCR.Migration("8bc51919-42da-4b27-92bc-75f660eec26b")]
		public override void @CriInternalLateUpdate() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AudioStubs.AudioAtomSourceBase::CriInternalLateUpdate():System.Void"); }

		public abstract global::OpenPCR.AudioStubs.AudioAtomExPlayback @Play();

		protected abstract global::OpenPCR.AudioStubs.AudioAtomExAcb @GetAcb();

		protected abstract void @PlayOnStart();


		[global::OpenPCR.Migration("39d5ef25-acd5-4082-9e33-506566cc7571")]
		public void @Stop() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AudioStubs.AudioAtomSourceBase::Stop():System.Void"); }

		public float @volume
		{


			[global::OpenPCR.Migration("6eaee9a1-4ca8-4e33-b985-31cd813061e9")]
			get { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AudioStubs.AudioAtomSourceBase::get_volume():System.Single"); }


			[global::OpenPCR.Migration("39a983e6-df7b-40c9-b469-99446960b02c")]
			set { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AudioStubs.AudioAtomSourceBase::set_volume(System.Single):System.Void"); }
		}
	}
}
namespace OpenPCR.AudioStubs
{

	public unsafe abstract class @AudioDisposable : global::System.IDisposable
	{


		[global::OpenPCR.Migration("9dc61655-0b00-450b-a5f8-c407b858f284")]
		public @AudioDisposable() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AudioStubs.AudioDisposable::.ctor()"); }

		public abstract void @Dispose();
	}
}
namespace OpenPCR.AudioStubs
{

	public unsafe abstract class @AudioMonoBehaviour : global::OpenPCR.Runtime.Api.MonoBehaviour
	{


		[global::OpenPCR.Migration("a0c24d5c-a23c-4002-9c40-8ed4b1fa2f4e")]
		public @AudioMonoBehaviour() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AudioStubs.AudioMonoBehaviour::.ctor()"); }

		public abstract void @CriInternalUpdate();

		public abstract void @CriInternalLateUpdate();
	}
}
