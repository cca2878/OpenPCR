using global::OpenPCR.AnimKit.Scene;
using global::OpenPCR.Runtime.Api;
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace Elements
{
	public class ResourceDefineData : Singleton<ResourceDefineData>
	{
		public class TypeData
		{
			public Type SystemType { get; private set; }
			public string Extention { get; private set; }

			[global::OpenPCR.Migration("8754ff3b-063a-48ab-885f-a4c698b97e5c")]
			public TypeData(Type _systemType, string _extention)
			{
				SystemType = _systemType;
				Extention = _extention;
			}
		}

		private static readonly List<string> withoutStringForBundleNameList = new List<string>
		{
			".atlas",
			".skel",
			"_Alpha",
			"_Atlas",
			"_Material",
			"_SkeletonData",
			".asset",
			"_Asset",
			"_Additive",
			"_TypeA",
			"_TypeB",
			"_TypeC",
			"_TypeD",
			"_TypeE",
			"_TypeF",
			"_TypeG",
			"_TypeH",
			"_TypeI",
			"_TypeJ",
			"_SpriteGrayScaleAlpha"
		};
		private static readonly string[] withoutStringForBundleNameIgnoreArray = new string[1]
		{
			"_Mask_Alpha"
		};
		public static readonly Dictionary<eResourceDataType, TypeData> TypeDataDictionary = new Dictionary<eResourceDataType, TypeData>
		{
			{
				eResourceDataType.PREFAB,
				new TypeData(typeof(GameObject), ".prefab")
			},
			{
				eResourceDataType.TEXTURE,
				new TypeData(typeof(Texture2D), ".png")
			},
			{
				eResourceDataType.TEXT,
				new TypeData(typeof(object), ".txt")
			},
			{
				eResourceDataType.CSV,
				new TypeData(typeof(object), ".csv")
			},
			{
				eResourceDataType.SPINE,
				new TypeData(typeof(SkeletonDataAsset), ".asset")
			},
			{
				eResourceDataType.MATERIAL,
				new TypeData(typeof(Material), ".mat")
			},
			{
				eResourceDataType.FONT,
				new TypeData(typeof(object), ".otf")
			},
			{
				eResourceDataType.BYTES,
				new TypeData(typeof(object), ".bytes")
			},
			{
				eResourceDataType.CDB,
				new TypeData(typeof(object), ".cdb")
			}
		};
		private Dictionary<eResourceId, ResourceDefineRecord> resourceDefineAllDictionary;
		private Dictionary<eBundleId, BundleDefineRecord> bundleDefineAllDictionary;
		private Dictionary<eBundleId, Dictionary<long, BundleRelationRecord>> bundleRelationDictionary;


		[global::OpenPCR.Migration("adf7d0e5-ce6c-446b-8c82-32fd8ee3b636")]
		public static ResourceDefineRecord GetResourceDefineRecord(eResourceId _resourceId)
		{
			if (Singleton<ResourceDefineData>.Instance != null)
				_ = Singleton<ResourceDefineData>.Instance.resourceDefineAllDictionary.Count;
			if (Singleton<ResourceDefineData>.Instance.resourceDefineAllDictionary.TryGetValue(_resourceId, out var value))
				return value;
			return null;
		}

		[global::OpenPCR.Migration("9231a127-6147-4dfb-86ad-b5f34f29fea3")]
		public static BundleRelationRecord GetBundleRelationRecord(BundleRelationBundleIdAndIndex _bundle)
		{
			return GetBundleRelationRecord(_bundle.BundleId, _bundle.Index);
		}

		[global::OpenPCR.Migration("ea0d0636-aa59-492e-aba0-5f7fbc747a28")]
		public static BundleRelationRecord GetBundleRelationRecord(eBundleId _bundleId, long _bundleIndex = 0L)
		{
			if (Singleton<ResourceDefineData>.Instance.bundleRelationDictionary.TryGetValue(_bundleId, out var indexDictionary) && indexDictionary.TryGetValue(_bundleIndex, out var value))
				return value;
			return null;
		}

		[global::OpenPCR.Migration("fc8fd983-cc93-4f3c-84e6-31bcbc3e640b")]
		public static string GetBundleFilenameFormat(eBundleId _bundleId, bool _isNothingAble = false)
		{
			Dictionary<eBundleId, BundleDefineRecord> dictionary = Singleton<ResourceDefineData>.Instance.bundleDefineAllDictionary;
			BundleDefineRecord value = null;
			if (dictionary.TryGetValue(_bundleId, out value))
			{
				return value.PathName;
			}

			return null;
		}

		[global::OpenPCR.Migration("ca5084ae-ecf2-4a60-9d00-16d079798a16")]
		public static string GetBundleFilename(eBundleId _bundleId, long _resourceIndex = 0L, bool _isNothingAble = false)
		{
			string bundleFilenameFormat = GetBundleFilenameFormat(_bundleId, _isNothingAble);
			if (bundleFilenameFormat == null)
			{
				return null;
			}

			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("a/");
			stringBuilder.Append(ResourceManager.MakePathNameByIndex(bundleFilenameFormat, _resourceIndex));
			stringBuilder.Append(".unity3d");
			return stringBuilder.ToString();
		}

		[global::OpenPCR.Migration("d965bd64-1667-41e8-a6f5-8f145a33f4df")]
		public static string GetPath(eResourceId _resourceId, long _resourceIndex = 0L, bool _isNothingAble = false)
		{
			ResourceDefineRecord resourceDefineRecord = GetResourceDefineRecord(_resourceId);
			if (resourceDefineRecord != null)
			{
				return ResourceManager.MakePathNameByIndex(resourceDefineRecord.PathName, _resourceIndex);
			}

			return null;
		}

		[global::OpenPCR.Migration("aa14bd67-7cc6-4ae2-814e-d824defe5ff7")]
		public static eResourceDataType GetType(eResourceId _resourceId)
		{
			return GetResourceDefineRecord(_resourceId).Type;
		}

		[global::OpenPCR.Migration("1f53ab49-b2a4-4075-8929-110125c61358")]
		public static eResourceLoadType GetLoadType(eResourceId _resourceId)
		{
			return GetResourceDefineRecord(_resourceId).LoadType;
		}

		[global::OpenPCR.Migration("a900cb88-556b-4ee3-b25c-a14762547423")]
		public static string GetBundleFilename(eResourceId _resourceId, long _resourceIndex = 0L, bool _isNothingAble = false)
		{
			return ResourceDefinePathToAssetName(GetPath(_resourceId, _resourceIndex, _isNothingAble));
		}

		[global::OpenPCR.Migration("31112069-0041-4ac4-a1b5-f82485d350b2")]
		public static long ModificationResourceIndex(eResourceId _resourceId, long _resourceIndex)
		{
			if (!isIncludeNumberInPathFormat(GetResourceDefineRecord(_resourceId).PathName))
			{
				return 0L;
			}

			return _resourceIndex;
		}

		[global::OpenPCR.Migration("1724fe50-555f-4b24-9ed5-31594df38bc5")]
		public static long ModificationBundleIndex(eBundleId _bundleId, long _resourceIndex)
		{
			if (!isIncludeNumberInPathFormat(GetBundleFilenameFormat(_bundleId)))
			{
				return 0L;
			}

			return _resourceIndex;
		}

		[global::OpenPCR.Migration("1285f3ae-7897-474c-bf60-87cf5713bb9e")]
		public static Type GetSystemType(eResourceId _resourceId)
		{
			return GetSystemTypeFromResourceDataType(GetType(_resourceId));
		}

		[global::OpenPCR.Migration("c11f7afe-5dda-457d-94f8-efd1ab295744")]
		public static Type GetSystemTypeFromResourceDataType(eResourceDataType _type)
		{
			TypeData value = null;
			if (TypeDataDictionary.TryGetValue(_type, out value))
			{
				return value.SystemType;
			}

			return typeof(object);
		}

		[global::OpenPCR.Migration("b8fa09eb-1334-44a9-9d10-8f85da8edf8c")]
		public static string GetFileNameWithoutExtensionSpecial(string _assetPath, int _folder_path_index_category = 3)
		{
			string[] array = _assetPath.Split(new char[1] { '/' });
			for (int i = _folder_path_index_category + 1; i < array.Length - 1; i++)
			{
				string text = array[i];
				if (Regex.IsMatch(text, ".*_BUNDLE$") && i <= array.Length - 2)
				{
					return text.Replace("_BUNDLE", "").ToLower();
				}

				if (Regex.IsMatch(text, ".*_BUNDLEROOT$") && i <= array.Length - 3)
				{
					return array[i + 1].ToLower();
				}
			}

			return GetAssetBundleFilenameFromPath(_assetPath);
		}

		[global::OpenPCR.Migration("d7b0fe21-c5c6-4a3f-a187-4efe18f16a7c")]
		public static string GetAssetBundleFilenameFromPath(string _assetPath)
		{
			string text = Path.GetFileNameWithoutExtension(_assetPath);
			bool flag = false;
			string[] array = _assetPath.Split(new char[1] { '/' });
			if (Regex.IsMatch(array[array.Length - 2], ".*_BUNDLENAMECUT$"))
			{
				flag = true;
			}

			string[] array2 = withoutStringForBundleNameIgnoreArray;
			foreach (string text2 in array2)
			{
				int num = text.IndexOf(text2);
				if (num != -1 && num + text2.Length == text.Length)
				{
					return text.ToLower();
				}
			}

			foreach (string withoutStringForBundleName in withoutStringForBundleNameList)
			{
				int num2 = text.IndexOf(withoutStringForBundleName);
				if (num2 != -1 && num2 + withoutStringForBundleName.Length == text.Length)
				{
					text = text.Substring(0, num2);
				}
			}

			text = text.ToLower();
			if (flag)
			{
				string value = "_cut_";
				int num3 = text.IndexOf(value);
				if (num3 != -1)
				{
					text = text.Substring(0, num3);
				}
			}

			return text;
		}

		[global::OpenPCR.Migration("edee8dd9-c655-4a1f-a000-71425c1c4015")]
		private static bool isIncludeNumberInPathFormat(string _path)
		{
			return _path.IndexOf('{') != -1;
		}

		[global::OpenPCR.Migration("b227c2a2-d1df-42d2-81fa-7e1836e8e63a")]
		public static string ResourceDefinePathToAssetName(string _path)
		{
			if (_path.IsNullOrEmpty())
				return null;
			string[] array = _path.Split(new char[] { '/' });
			if (array.Length <= 1)
				return null;
			string value = array[0].ToLower();
			string extension = Path.GetExtension(_path);
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("a/");
			stringBuilder.Append(value);
			stringBuilder.Append("_");
			stringBuilder.Append(GetFileNameWithoutExtensionSpecial(_path, 0));
			if (!_path.Contains("_BUNDLE/") && !_path.Contains("_BUNDLEROOT/"))
				stringBuilder.Append(extension);
			stringBuilder.Append(".unity3d");
			return stringBuilder.ToString();
		}
	}
}
