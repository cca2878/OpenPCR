using global::OpenPCR.AnimKit;
using global::OpenPCR.AnimKit.Scene;
namespace OpenPCR.AnimKit.Scene
{
	[global::OpenPCR.Migration("77fa79ab-940e-48be-9753-9d7ceff55094")]
	public interface ISkeletonAnimation
	{
		Skeleton Skeleton { get; }

		event UpdateBonesDelegate UpdateLocal;
		event UpdateBonesDelegate UpdateWorld;
		event UpdateBonesDelegate UpdateComplete;
		void LateUpdate();
	}
}
