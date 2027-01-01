namespace Elements
{
	public class ClanBattleFinishReceiveParam : BaseReceiveParam
	{

		[global::OpenPCR.Migration("cd1ed071-aacb-4dff-aaf4-b48dedec47ef")]
		public ClanBattleFinishReceiveParam()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.ClanBattleFinishReceiveParam account/server response initialization producer");
		}
		public global::System.Int32 Dead { get; private set; }
	}
}
