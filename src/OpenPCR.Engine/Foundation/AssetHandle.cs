using global::OpenPCR.Foundation;
using System.IO;
using System.Runtime.CompilerServices;

namespace OpenPCR.Foundation
{
	public class AssetHandle
	{
		[global::OpenPCR.Migration("6c6965d9-9638-4986-930c-f37efee1469d")]
		public enum AssetType : byte
		{
			Manifests,
			AppResBundle,
			AssetBundle,
			Sound,
			Movie
		}

		[global::OpenPCR.Migration("9593a4d7-d30e-4499-8948-53305d492e24")]
		public enum unloadType : byte
		{
			None,
			Common,
			Temp
		}

		public string name { get; }
		public ulong XXHash64Number { get; }
		public string Md5 { get; private set; }
		public AssetBundleEditTag.eDlCategory DlCategory { get; }
		public int datasize { get; }

		private bool isRedownloadAsset;
		private bool checkedRedownload;
		public bool isReDownloadAsset
		{
			[global::OpenPCR.Migration("d97de4d4-7fdd-4e61-944c-a80f9663928f")]
			get
			{
				if (checkedRedownload)
					return isRedownloadAsset;
				ResourcesManager resources = Toolbox.ResourcesManager;
				if (resources is null || resources.IsUseAssetBundle() || !name.StartsWith("a/"))
					throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.AssetHandle::get_isReDownloadAsset():System.Boolean");
				isRedownloadAsset = false;
				checkedRedownload = true;
				return isRedownloadAsset;
			}

			[global::OpenPCR.Migration("6bb5d6f2-2d10-45be-a22a-f87151f3b217")]
			set
			{
				isRedownloadAsset = value;
				checkedRedownload = true;
			}
		}

		public AssetType assetType { get; }
		public bool reference { get; set; }
		public unloadType unloadFlag { get; set; }

		[global::OpenPCR.Migration("2deb2233-949c-43b4-8f2e-f3b9fb8da511")]
		public AssetHandle(string _name, string _md5, string _xxhash64, string _stringCategory, string _size, AssetType _assetType)
		{
			AssetManager manager = Toolbox.AssetManager;
			name = _name;
			assetType = _assetType;
			DlCategory = manager.GetDownloadCategoryEnum(_stringCategory);
			Md5 = _md5;
			XXHash64Number = XXHash64Utility.XXHash64StringToU64(_xxhash64);
			unloadFlag = unloadType.None;
			if (ReferenceEquals(Toolbox.AssetManager, null))
				throw new System.NullReferenceException();
			datasize = int.TryParse(_size, out var result) ? result : 0;
			if (string.IsNullOrEmpty(_xxhash64))
				isReDownloadAsset = true;
		}

		[global::OpenPCR.Migration("fbda1f50-b7e5-4752-9594-85ab7015e845")]
		public bool Unload()
		{
			if (unloadFlag == unloadType.None && reference && IsAssetBundle())
			{
				reference = false;
				Toolbox.AssetManager.UnloadAssetBundle(name);
			}

			return true;
		}

		[global::OpenPCR.Migration("30a964d9-80db-4a2e-b1ee-91aeea0c0442")]
		public bool UnloadTemporary()
		{
			if (unloadFlag == unloadType.Temp && reference && IsAssetBundle())
			{
				reference = false;
				Toolbox.AssetManager.UnloadAssetBundle(name);
			}

			return true;
		}

		[global::OpenPCR.Migration("3e1901bd-8c7b-4fe7-b518-2fc4c90e9605")]
		public bool UnloadCommon()
		{
			if (unloadFlag == unloadType.Common && reference && IsAssetBundle())
			{
				reference = false;
				Toolbox.AssetManager.UnloadAssetBundle(name);
			}

			return true;
		}

		[global::OpenPCR.Migration("69e2ab0b-f4c7-46a8-9945-7ebc3c9ecdcb")]
		public bool IsAssetBundle()
		{
			if (assetType != AssetType.AssetBundle)
			{
				return assetType == AssetType.AppResBundle;
			}

			return true;
		}
	}
}
