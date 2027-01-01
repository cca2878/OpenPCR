using System;
using System.Collections.Generic;

namespace Elements
{
	[Serializable]
	public class CutInData
	{
		public List<int> CutInPlayedCharaList = new List<int>();
		public ePlaybackType PlaybackType;
		[global::OpenPCR.Migration("c42e500f-79fd-4b5b-8938-baeece8cd52b")]
		public CutInData()
		{
			PlaybackType = ePlaybackType.EVERY_TIME;
		}

		[global::OpenPCR.Migration("2c595623-c144-4642-97ac-3dfc2f00b17f")]
		public void AddCharaIdPlayedCutIn(int charaId)
		{
			CutInPlayedCharaList.Add(charaId);
		}

		[global::OpenPCR.Migration("601254e8-02e6-4ac2-a6e7-8d94e9173242")]
		public bool IsCutInPlayedChara(int unitId)
		{
			return CutInPlayedCharaList.Contains(UnitUtility.GetCharaId(unitId));
		}
	}
}
