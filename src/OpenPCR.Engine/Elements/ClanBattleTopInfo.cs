namespace Elements
{
	public class ClanBattleTopInfo
	{
		public int ClanBattleMode { get; set; }
		[global::OpenPCR.Migration("4929fdc9-a9b2-4fa5-b99c-d0473d15ae13")]
		public ClanBattleTopInfo()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.ClanBattleTopInfo::.ctor() (clan lobby)");
		}
		[global::OpenPCR.Migration("09af7013-af45-4158-9311-7a4d6ad572d2")]
		public bool IsSingleBattleMode()
		{
			return ClanBattleMode == 1;
		}
		[global::OpenPCR.Migration("abf173f2-e797-414e-98fc-56675ee4f41d")]
		public void ResetData()
		{
			// Lobby response production creates reward, ranking, carry-over and clan API records; the battle mode reader preserves the actual stored ClanBattleMode.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.ClanBattleTopInfo::ResetData");
		}
	}
}
