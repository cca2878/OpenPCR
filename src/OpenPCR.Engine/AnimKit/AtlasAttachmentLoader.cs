using global::OpenPCR.AnimKit;
using System;
namespace OpenPCR.AnimKit
{
	public class AtlasAttachmentLoader : AttachmentLoader
	{
		private Atlas[] atlasArray;
		[global::OpenPCR.Migration("e90317b7-4077-458d-9839-81429a2569d8")]
		public AtlasAttachmentLoader(params Atlas[] atlasArray)
		{
			if (atlasArray == null)
			{
				throw new ArgumentNullException("atlas array cannot be null.");
			}

			this.atlasArray = atlasArray;
		}

		[global::OpenPCR.Migration("ffe61c6c-b22b-4133-964f-2f9e68533676")]
		public RegionAttachment NewRegionAttachment(Skin skin, string name, string path)
		{
			AtlasRegion atlasRegion = FindRegion(path);
			if (atlasRegion == null)
			{
				throw new ArgumentException($"Region not found in atlas: {path} (region attachment: {name})");
			}

			RegionAttachment regionAttachment = new RegionAttachment(name);
			regionAttachment.RendererObject = atlasRegion;
			regionAttachment.SetUVs(atlasRegion.u, atlasRegion.v, atlasRegion.u2, atlasRegion.v2, atlasRegion.rotate);
			regionAttachment.regionOffsetX = atlasRegion.offsetX;
			regionAttachment.regionOffsetY = atlasRegion.offsetY;
			regionAttachment.regionWidth = atlasRegion.width;
			regionAttachment.regionHeight = atlasRegion.height;
			regionAttachment.regionOriginalWidth = atlasRegion.originalWidth;
			regionAttachment.regionOriginalHeight = atlasRegion.originalHeight;
			return regionAttachment;
		}

		[global::OpenPCR.Migration("3c1394f4-3c40-4c41-962f-b871cb184ec5")]
		public MeshAttachment NewMeshAttachment(Skin skin, string name, string path)
		{
			AtlasRegion atlasRegion = FindRegion(path);
			if (atlasRegion == null)
			{
				throw new ArgumentException($"Region not found in atlas: {path} (region attachment: {name})");
			}

			return new MeshAttachment(name)
			{
				RendererObject = atlasRegion,
				RegionU = atlasRegion.u,
				RegionV = atlasRegion.v,
				RegionU2 = atlasRegion.u2,
				RegionV2 = atlasRegion.v2,
				RegionRotate = atlasRegion.rotate,
				regionOffsetX = atlasRegion.offsetX,
				regionOffsetY = atlasRegion.offsetY,
				regionWidth = atlasRegion.width,
				regionHeight = atlasRegion.height,
				regionOriginalWidth = atlasRegion.originalWidth,
				regionOriginalHeight = atlasRegion.originalHeight
			};
		}

		[global::OpenPCR.Migration("4e7ca4e0-0069-4294-b937-ae418aedb7c2")]
		public BoundingBoxAttachment NewBoundingBoxAttachment(Skin skin, string name)
		{
			return new BoundingBoxAttachment(name);
		}

		[global::OpenPCR.Migration("f423bf20-f170-41cf-a854-a92063bae59c")]
		public PathAttachment NewPathAttachment(Skin skin, string name)
		{
			return new PathAttachment(name);
		}

		[global::OpenPCR.Migration("d0dce74f-f1ff-43b3-b84a-1c4012d3d2a1")]
		public PointAttachment NewPointAttachment(Skin skin, string name)
		{
			return new PointAttachment(name);
		}

		[global::OpenPCR.Migration("e6397a59-9a08-408f-abc3-26db4474fa9c")]
		public ClippingAttachment NewClippingAttachment(Skin skin, string name)
		{
			return new ClippingAttachment(name);
		}

		[global::OpenPCR.Migration("bff4028a-0216-42ff-8f6d-5336d32b866e")]
		public AtlasRegion FindRegion(string name)
		{
			for (int i = 0; i < atlasArray.Length; i++)
			{
				AtlasRegion atlasRegion = atlasArray[i].FindRegion(name);
				if (atlasRegion != null)
				{
					return atlasRegion;
				}
			}

			return null;
		}
	}
}
