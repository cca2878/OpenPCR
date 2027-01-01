namespace OpenPCR.Runtime.Api
{
	public sealed class Light : Behaviour
	{
		[global::OpenPCR.Migration("b57f49f3-5634-48ca-ac9f-5ad31facf9b6")]
		public Light()
		{
		}

		public Color color
		{
			[global::OpenPCR.Migration("f619ca4e-f636-4427-921b-f07ffbdcb138")]
			get { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.Light::get_color():OpenPCR.Runtime.Api.Color"); }
			[global::OpenPCR.Migration("c1b7657e-271b-45db-b112-1b4783daba41")]
			set { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.Light::set_color(OpenPCR.Runtime.Api.Color):System.Void"); }
		}
	}
}
