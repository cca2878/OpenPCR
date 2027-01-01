using global::OpenPCR.AnimKit;
namespace OpenPCR.AnimKit
{
	[global::OpenPCR.Migration("c947a184-5d42-493b-ac28-dddeafae5d6b")]
	public interface AttachmentLoader
	{
		RegionAttachment NewRegionAttachment(Skin skin, string name, string path);

		MeshAttachment NewMeshAttachment(Skin skin, string name, string path);

		BoundingBoxAttachment NewBoundingBoxAttachment(Skin skin, string name);

		PathAttachment NewPathAttachment(Skin skin, string name);

		PointAttachment NewPointAttachment(Skin skin, string name);

		ClippingAttachment NewClippingAttachment(Skin skin, string name);
	}
}
