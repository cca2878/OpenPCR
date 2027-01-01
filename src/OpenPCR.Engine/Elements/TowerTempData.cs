using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Elements
{
	public class TowerTempData
	{
		public int UseSkipTicketNum = 1;
		public bool IsRehearsal;
		public int LastChallengedExQuestId = -1;
		public int ExFrameRate = 30;
		public List<string> battleLogList;
		public eBattleResult ReplayBackupTowerBattleResult = eBattleResult.INVALID_VALUE;

		[global::OpenPCR.Migration("f88232be-0b13-4913-bfb6-be42be296d74")]
		public TowerTempData()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.TowerTempData::.ctor() (tower challenge)");
		}
	}
}
