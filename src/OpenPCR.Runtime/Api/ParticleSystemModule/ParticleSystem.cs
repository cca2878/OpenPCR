using global::OpenPCR.Runtime.Api;
namespace OpenPCR.Runtime.Api
{










	public unsafe sealed class @ParticleSystem : global::OpenPCR.Runtime.Api.Component
	{


		[global::OpenPCR.Migration("8c125e66-ef5c-46f5-b5dc-698301a735d3")]
		public @ParticleSystem() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem::.ctor()"); }



		[global::OpenPCR.Migration("828824e7-9569-4c8e-8cdb-f8419b8c79ed")]
		public void @Play(bool @withChildren) { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem::Play(System.Boolean):System.Void"); }


		[global::OpenPCR.Migration("63b86367-ec3e-4038-92dc-f32d0e30c7e3")]
		public void @Play() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem::Play():System.Void"); }



		[global::OpenPCR.Migration("dff298f0-0f97-493f-ba3f-84c9f8b61bf6")]
		public void @Pause(bool @withChildren) { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem::Pause(System.Boolean):System.Void"); }


		[global::OpenPCR.Migration("a66bcf6f-8a5d-454d-a0ae-2e6b5acb6f3c")]
		public void @Stop(bool @withChildren) { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem::Stop(System.Boolean):System.Void"); }



		[global::OpenPCR.Migration("97953553-ebf2-4847-96a1-a1c2c4fc8f9e")]
		public void @Clear(bool @withChildren) { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem::Clear(System.Boolean):System.Void"); }

		public bool @isPaused
		{



			[global::OpenPCR.Migration("3ab7d18f-3b32-493c-a0ea-781b9fa584f9")]
			get { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem::get_isPaused():System.Boolean"); }
		}

		public float @time
		{



			[global::OpenPCR.Migration("a4408686-4b1f-4c6b-913d-6a9eee048caa")]
			get { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem::get_time():System.Single"); }



			[global::OpenPCR.Migration("d95213fa-e4dc-453c-8733-f5e5f364fc48")]
			set { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem::set_time(System.Single):System.Void"); }
		}

		public global::OpenPCR.Runtime.Api.ParticleSystem.MainModule @main
		{


			[global::OpenPCR.Migration("d37009c5-24d1-4ce6-9cb9-b804bcf42a32")]
			get { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem::get_main():OpenPCR.Runtime.Api.ParticleSystem+MainModule"); }
		}

		public global::OpenPCR.Runtime.Api.ParticleSystem.EmissionModule @emission
		{


			[global::OpenPCR.Migration("d5ba44f7-a7e9-4091-9cce-4d0e00c5ca3e")]
			get { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem::get_emission():OpenPCR.Runtime.Api.ParticleSystem+EmissionModule"); }
		}

		[global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1)]
		public unsafe struct @MainModule
		{


			internal global::OpenPCR.Runtime.Api.ParticleSystem @m_ParticleSystem;


			[global::OpenPCR.Migration("2d4d29cf-8aa6-48c1-be4c-82f6a7e7af09")]
			internal @MainModule(global::OpenPCR.Runtime.Api.ParticleSystem @particleSystem) { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem+MainModule::.ctor(OpenPCR.Runtime.Api.ParticleSystem)"); }

			public float @startDelayMultiplier
			{


				[global::OpenPCR.Migration("7070ada7-c2f2-4200-9d41-56fa78b797af")]
				get { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem+MainModule::get_startDelayMultiplier():System.Single"); }



				[global::OpenPCR.Migration("a7030efc-7772-4f3b-9e62-4ec426dd1a5c")]
				set { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem+MainModule::set_startDelayMultiplier(System.Single):System.Void"); }
			}

			public bool @playOnAwake
			{
				[global::OpenPCR.Migration("5190f56a-3863-49b5-b997-642854ee25da")]
				get { throw new global::OpenPCR.OutOfBoundaryException("ParticleSystem.MainModule.playOnAwake"); }
				[global::OpenPCR.Migration("3c28203e-5187-4287-a6a5-8d7c8200aafa")]
				set { throw new global::OpenPCR.OutOfBoundaryException("ParticleSystem.MainModule.playOnAwake"); }
			}
		}

		[global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1)]
		public unsafe struct @EmissionModule
		{


			internal global::OpenPCR.Runtime.Api.ParticleSystem @m_ParticleSystem;


			[global::OpenPCR.Migration("5b1aeb09-4938-4cde-8ee9-08fc53d690ae")]
			internal @EmissionModule(global::OpenPCR.Runtime.Api.ParticleSystem @particleSystem) { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem+EmissionModule::.ctor(OpenPCR.Runtime.Api.ParticleSystem)"); }

			public bool @enabled
			{



				[global::OpenPCR.Migration("ac91b1cd-2835-4ca6-8f5b-abecfed6b8aa")]
				set { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.ParticleSystem+EmissionModule::set_enabled(System.Boolean):System.Void"); }
			}
		}
	}
}
