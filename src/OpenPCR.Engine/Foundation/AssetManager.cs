using global::OpenPCR.Foundation;
using global::OpenPCR.Runtime.Api;
using System.IO;
using Common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using Elements;

namespace OpenPCR.Foundation
{
	[global::OpenPCR.ImplicitMigration("b076df36-d24c-4e4e-8e76-3d651e471c0f")]
	public class AssetManager : MonoBehaviour, IManager
	{
		private Dictionary<string, AssetHandle> handleDictionary = new Dictionary<string, AssetHandle>();
		private Dictionary<string, AssetBundleObject> objectDictionary = new Dictionary<string, AssetBundleObject>();
		private Dictionary<string, AssetBundleEditTag.eDlCategory> stringToAssetBundleDownloadCategoryDictionary;
		[global::OpenPCR.Migration("b6fd9403-e640-4b80-b529-5db2fac1aa9b")]
		public AssetBundleEditTag.eDlCategory GetDownloadCategoryEnum(string _downloadCategoryString)
		{
			return stringToAssetBundleDownloadCategoryDictionary.TryGetValue(_downloadCategoryString, out var value) ? value : AssetBundleEditTag.eDlCategory.NONE;
		}

		public Dictionary<string, eDlStorage> DirectoryToDlStorageDictionary;
		public string[] StorageToPathArray = new string[2];
		private object _lockObjectForManifestHashStore = new object();


		[global::OpenPCR.Migration("b83f56e0-d663-4e75-a959-8dfe6df0593d")]
		public void SetAssetBundle(string filename, AssetBundle assetbundle)
		{
			if (objectDictionary.TryGetValue(filename, out AssetBundleObject value))
			{
				for (int i = 0; i < value.objectArray.Count; i++)
				{
					global::OpenPCR.Runtime.Api.Object.DestroyImmediate(value.objectArray[i].baseObject, allowDestroyingAssets: true);
				}

				value.objectArray.Clear();
				value.assetBundle.Unload(unloadAllLoadedObjects: true);
				value.assetBundle = assetbundle;
			}
			else
			{
				value = new AssetBundleObject();
				value.assetBundle = assetbundle;
				objectDictionary.Add(filename, value);
			}
		}

		[global::OpenPCR.Migration("e76417ba-30c4-4c93-a7f2-3ba9825c4a48")]
		public void SetObjectList(string filename, List<AssetObject> objectList)
		{
			if (objectDictionary.TryGetValue(filename, out AssetBundleObject value))
			{
				value.objectArray = objectList;
			}
		}

		[global::OpenPCR.Migration("0b0695cd-67e1-4a27-84fb-284b87d69401")]
		public bool HasObjectList(string _assetName)
		{
			AssetBundleObject value;
			return objectDictionary.TryGetValue(_assetName, out value);
		}

		[global::OpenPCR.Migration("086611f9-5516-4dd2-a660-f555ca6703c3")]
		public global::OpenPCR.Runtime.Api.Object LoadObject(string objectName, Type type, bool isIfFindLoad = false)
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append(objectName.ToLower() + ".");
			foreach (AssetBundleObject value in objectDictionary.Values)
			{
				int count = value.objectArray.Count;
				for (int i = 0; i < count; i++)
				{
					if (value.objectArray[i].baseObject != null && value.objectArray[i].basePath.IndexOf(stringBuilder.ToString()) != -1 && (value.objectArray[i].baseObject.GetType() == type || value.objectArray[i].baseObject.GetType().IsSubclassOf(type)))
					{
						return value.objectArray[i].baseObject;
					}
				}
			}

			return null;
		}

		[global::OpenPCR.Migration("5d882ff8-3661-4aeb-967d-18bdacf50805")]
		public void RegistCommonAsset(string assetName)
		{
			AssetHandle value = null;
			if (handleDictionary.TryGetValue(assetName, out value))
			{
				value.unloadFlag = AssetHandle.unloadType.Common;
			}
		}

		[global::OpenPCR.Migration("254bde51-1d8b-4864-bc47-486df1c9ded2")]
		public AssetHandle GetAssetHandle(string assetName, bool isWarning = true)
		{
			handleDictionary.TryGetValue(assetName, out AssetHandle value);
			return value;
		}

		[global::OpenPCR.Migration("eeb40380-605c-4637-a37f-7a88bc0d1c95")]
		public AssetBundleObject GetAssetBundleObject(string assetName)
		{
			return objectDictionary.TryGetValue(assetName, out var value) ? value : null;
		}

		[global::OpenPCR.Migration("dbedef6e-5557-4fc0-917c-4c929de617a1")]
		public bool FileExists(string _path) => System.IO.File.Exists(_path);
		[global::OpenPCR.Migration("04c10409-9493-4487-9a46-08f15b995cbc")]
		public string BuildAssetLocalCachePathPreinSupported(string _assetName)
		{
			string path = BuildAssetLocalCachePath(_assetName, false, false, false);
			if (FileExists(path))
				return path;
			return BuildAssetLocalCachePath(_assetName, true, false, false);
		}

		[global::OpenPCR.Migration("97460e72-55d7-429d-be68-f96f6eb89135")]
		public static string BuildAssetLocalCachePath(string _assetName, bool _isPreinAssetBundle = false, bool _isAssetNameOnly = false, bool _isSaveForDownload = false)
		{
			string filename = System.IO.Path.GetFileName(_assetName);
			string directory = _assetName.Substring(0, _assetName.Length - filename.Length);
			return BuildAssetLocalCachePath(directory, filename, _isPreinAssetBundle, _isAssetNameOnly, _isSaveForDownload);
		}

		[global::OpenPCR.Migration("b12fd202-71d6-4a8b-bcea-ca7769022d57")]
		public static string BuildAssetLocalCachePath(string _directory, string _filename, bool _isPreinAssetBundle, bool _isAssetNameOnly = false, bool _isSaveForDownload = false)
		{
			StringBuilder builder = buildRootAssetLocalCachePath(_directory, _isPreinAssetBundle, _isAssetNameOnly, _isSaveForDownload);
			builder.Append(_directory);
			builder.Append(_filename);
			return builder.ToString();
		}

		[global::OpenPCR.Migration("8e9c5763-a95e-47c3-9c0b-9adc45ba2e35")]
		private static StringBuilder buildRootAssetLocalCachePath(string _directory, bool _isPreinAssetBundle, bool _isAssetNameOnly, bool _isSaveForDownload)
		{
			StringBuilder builder = new StringBuilder();
			if (_isAssetNameOnly)
				return builder;
			if (_isPreinAssetBundle)
				throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.AssetManager::buildRootAssetLocalCachePath(System.String,System.Boolean,System.Boolean,System.Boolean):System.Text.StringBuilder");
			string directory = _directory.Substring(0, _directory.Length - 1);
			AssetManager manager = Toolbox.AssetManager;
			builder.Append(manager.StorageToPathArray[(int)manager.DirectoryToDlStorageDictionary[directory]]);
			builder.Append("/");
			return builder;
		}

		[global::OpenPCR.Migration("a32f2314-8a00-40fe-b20f-4681f7fba589")]
		public void ClearAssetCacheAssetBundle()
		{
			foreach (KeyValuePair<string, AssetBundleObject> entry in objectDictionary)
			{
				AssetBundleObject value = entry.Value;
				List<AssetObject> objectArray = value.objectArray;
				if (objectArray != null)
					for (int i = 0; i < objectArray.Count; i++)
						global::OpenPCR.Runtime.Api.Object.DestroyImmediate(objectArray[i].baseObject, true);
				if (value.assetBundle != null)
					value.assetBundle.Unload(true);
			}

			objectDictionary.Clear();
			handleDictionary.Clear();
		}

		[global::OpenPCR.Migration("952812df-65f6-491f-8f52-000ab8ef8308")]
		public void UnloadAssetAll()
		{
			foreach (KeyValuePair<string, AssetHandle> entry in handleDictionary)
				entry.Value.Unload();
			List<string> unloadList = new List<string>();
			foreach (KeyValuePair<string, AssetBundleObject> entry in objectDictionary)
				if (!handleDictionary.ContainsKey(entry.Key) || !handleDictionary[entry.Key].reference)
					unloadList.Add(entry.Key);
			unloadList.ForEach(UnloadAssetBundle);
		}

		[global::OpenPCR.Migration("99657034-a040-419c-841e-50e6ef49f424")]
		public void UnloadAssetBundle(string assetName)
		{
			if (objectDictionary.TryGetValue(assetName, out var value))
			{
				int count = value.objectArray.Count;
				for (int i = 0; i < count; i++)
					global::OpenPCR.Runtime.Api.Object.DestroyImmediate(value.objectArray[i].baseObject, true);
				value.objectArray.Clear();
				if (value.assetBundle != null)
				{
					value.assetBundle.Unload(true);
					value.assetBundle = null;
				}

				objectDictionary.Remove(assetName);
			}
		}
	}
}
