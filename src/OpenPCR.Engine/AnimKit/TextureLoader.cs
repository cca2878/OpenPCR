using global::OpenPCR.AnimKit;
namespace OpenPCR.AnimKit
{
	[global::OpenPCR.Migration("7f08f2d5-ae8c-483c-b24e-05d57d7adb9d")]
	public interface TextureLoader
	{
		void Load(AtlasPage page, string path);
	}
}
