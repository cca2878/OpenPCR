using global::OpenPCR.Runtime.Api;

namespace OpenPCR.AnimKit.Scene.Modules
{
	public class SkeletonPartsRenderer : MonoBehaviour
	{

		private SkeletonRendererInstruction currentInstructions = new SkeletonRendererInstruction();

		public MeshRenderer MeshRenderer
		{
			[global::OpenPCR.Migration("39676a05-481d-4f26-ac23-f8d917f7ff15")]
			get
			{ throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AnimKit.Scene.Modules.SkeletonPartsRenderer::get_MeshRenderer():OpenPCR.Runtime.Api.MeshRenderer: runtime capability is unavailable."); }
		}

		[global::OpenPCR.Migration("c895f9d3-80d5-4983-b60a-4fa7550531fc")]
		public SkeletonPartsRenderer()
		{
		}
	}
}
