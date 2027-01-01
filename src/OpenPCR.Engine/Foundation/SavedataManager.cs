using global::OpenPCR.Runtime.Api;
using Common;

namespace OpenPCR.Foundation
{
	public class SavedataManager : MonoBehaviour, IManager
	{
		[global::OpenPCR.Migration("879f3de5-2998-4542-bfe6-a7c479214429")]
		public SavedataManager()
		{
		}

		[global::OpenPCR.Migration("d82fac61-7156-478d-b4c2-1b7d8cb1e7cd")]
		public void Save()
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.SavedataManager::Save():System.Void");
		}

		[global::OpenPCR.Migration("9877b605-227b-41f9-9ab4-41970cfa6b93")]
		public int GetInt(eSaveKey _eKey, int _defaultValue = 0, bool withOutViewID = false)
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.SavedataManager::GetInt(Common.eSaveKey,System.Int32,System.Boolean):System.Int32");
		}

		[global::OpenPCR.Migration("36296e36-8e17-4f90-a4a4-318231957bfa")]
		public int GetIntForStringKey(string _key, int _defaultValue = 0, bool withOutViewID = false)
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.SavedataManager::GetIntForStringKey(System.String,System.Int32,System.Boolean):System.Int32");
		}

		[global::OpenPCR.Migration("4d38634d-e4a1-4247-95fa-b7232a0f3856")]
		public void SetInt(eSaveKey _eKey, int _value, bool withOutViewID = false)
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.SavedataManager::SetInt(Common.eSaveKey,System.Int32,System.Boolean):System.Void");
		}

		[global::OpenPCR.Migration("75669e3a-0b11-4a75-9b28-286e757286c6")]
		public void SetIntForStringKey(string _key, int _value, bool withOutViewID = false)
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.SavedataManager::SetIntForStringKey(System.String,System.Int32,System.Boolean):System.Void");
		}

		[global::OpenPCR.Migration("6d07d2c7-f7c3-486d-ae5b-f2e2d486cd70")]
		public bool GetBool(eSaveKey _eKey, bool _defaultValue = false, bool withOutViewID = false)
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.SavedataManager::GetBool(Common.eSaveKey,System.Boolean,System.Boolean):System.Boolean");
		}

		[global::OpenPCR.Migration("606c0ea0-a3f1-4ab6-b501-8f5bab05e24c")]
		public bool SetBool(eSaveKey _eKey, bool _value, bool withOutViewID = false)
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.SavedataManager::SetBool(Common.eSaveKey,System.Boolean,System.Boolean):System.Boolean");
		}

		[global::OpenPCR.Migration("77b96777-09d7-4210-ad0b-2c2de89f35e4")]
		public string GetString(eSaveKey _eKey, string _defaultValue = "", bool withOutViewID = false)
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.SavedataManager::GetString(Common.eSaveKey,System.String,System.Boolean):System.String");
		}

		[global::OpenPCR.Migration("bbaa9653-9625-458b-af2c-bc70ded748aa")]
		public void SetString(eSaveKey _eKey, string _value, bool withOutViewID = false)
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.SavedataManager::SetString(Common.eSaveKey,System.String,System.Boolean):System.Void");
		}

		[global::OpenPCR.Migration("678bd537-d11a-4688-871a-d6e2202e6bfc")]
		public bool SetIntArray(eSaveKey _eKey, int[] _intArray)
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.Foundation.SavedataManager::SetIntArray(Common.eSaveKey,System.Int32[]):System.Boolean");
		}
	}
}
