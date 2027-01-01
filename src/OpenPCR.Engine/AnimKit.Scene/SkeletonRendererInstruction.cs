using global::OpenPCR.AnimKit;
using global::OpenPCR.AnimKit.Scene;
namespace OpenPCR.AnimKit.Scene
{
	public class SkeletonRendererInstruction
	{
		public bool immutableTriangles;
		public readonly ExposedList<SubmeshInstruction> submeshInstructions = new ExposedList<SubmeshInstruction>();
		public bool hasActiveClipping;
		public int rawVertexCount = -1;
		public readonly ExposedList<Attachment> attachments = new ExposedList<Attachment>();
		[global::OpenPCR.Migration("f43dd035-cb03-44c7-a175-8717713e9d6c")]
		public SkeletonRendererInstruction()
		{
		}

		[global::OpenPCR.Migration("2b216ce5-14b8-41ee-a4ef-fc44ebd32e0a")]
		public void Set(SkeletonRendererInstruction other)
		{
			immutableTriangles = other.immutableTriangles;
			hasActiveClipping = other.hasActiveClipping;
			rawVertexCount = other.rawVertexCount;
			attachments.Clear(false);
			attachments.GrowIfNeeded(other.attachments.Capacity);
			attachments.Count = other.attachments.Count;
			other.attachments.CopyTo(attachments.Items);
			submeshInstructions.Clear(false);
			submeshInstructions.GrowIfNeeded(other.submeshInstructions.Capacity);
			submeshInstructions.Count = other.submeshInstructions.Count;
			other.submeshInstructions.CopyTo(submeshInstructions.Items);
		}
	}
}
