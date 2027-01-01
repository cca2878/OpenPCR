using global::OpenPCR.Runtime.Api;
namespace OpenPCR.Runtime.Api
{


	public unsafe class @BoxCollider : global::OpenPCR.Runtime.Api.Collider
	{


		[global::OpenPCR.Migration("7c9549f6-2882-426e-b89e-c3ac55e72dea")]
		public @BoxCollider() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.BoxCollider::.ctor()"); }

		public global::OpenPCR.Runtime.Api.Vector3 @size
		{


			[global::OpenPCR.Migration("1043ad55-ab61-4812-a41b-4210c477d8f2")]
			get { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.BoxCollider::get_size():OpenPCR.Runtime.Api.Vector3"); }


			[global::OpenPCR.Migration("918a1d38-f3db-46bd-9337-f205019d7e9c")]
			set { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.BoxCollider::set_size(OpenPCR.Runtime.Api.Vector3):System.Void"); }
		}
	}
}
namespace OpenPCR.Runtime.Api
{


	public unsafe class @Collider : global::OpenPCR.Runtime.Api.Component
	{


		[global::OpenPCR.Migration("f78585c8-f357-4f60-84de-7d4f59683c29")]
		public @Collider() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.Collider::.ctor()"); }

		public bool @enabled
		{


			[global::OpenPCR.Migration("1e5805f8-bafc-47af-81d6-03238ffab285")]
			get { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.Collider::get_enabled():System.Boolean"); }


			[global::OpenPCR.Migration("4d21ca81-caed-430d-861e-e6670ee8707a")]
			set { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.Collider::set_enabled(System.Boolean):System.Void"); }
		}
	}
}
