namespace OpenPCR.Runtime.Api
{
	public sealed class SpriteRenderer : Renderer
	{
		[global::OpenPCR.Migration("7d962aee-9a47-481d-b0cc-98baa0a13bd0")]
		public SpriteRenderer()
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.SpriteRenderer::.ctor()");
		}

		public Color color
		{
			[global::OpenPCR.Migration("9b300304-3416-45ee-9563-d883be4e7d7d")]
			get { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.SpriteRenderer::get_color():OpenPCR.Runtime.Api.Color"); }
			[global::OpenPCR.Migration("c2e31f86-d755-4f9b-8567-88c7cb452239")]
			set { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Runtime.Api.SpriteRenderer::set_color(OpenPCR.Runtime.Api.Color):System.Void"); }
		}
	}
}
