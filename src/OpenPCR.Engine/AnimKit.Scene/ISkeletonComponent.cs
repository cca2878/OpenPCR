using global::OpenPCR.AnimKit;
using global::OpenPCR.AnimKit.Scene;
namespace OpenPCR.AnimKit.Scene
{
	[global::OpenPCR.Migration("29f8654a-fc2c-4945-82db-fdf68979067b")]
	public interface ISkeletonComponent
	{
		SkeletonDataAsset SkeletonDataAsset { get; }

		Skeleton Skeleton { get; }
	}
}
