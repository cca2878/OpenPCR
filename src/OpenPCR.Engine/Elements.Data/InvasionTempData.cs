namespace Elements.Data
{
	public class InvasionTempData : IRelicTempData
	{
		[global::OpenPCR.Migration("31b1f4b4-67ef-44c0-a988-114f9dfc2bd7")]
		public InvasionTempData()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Invasion battle preparation is unsupported.");
		}

		[global::OpenPCR.Migration("5134a72c-488f-4c7d-8cae-e600e61391e0")]
		public int GetTargetValueForGiveValueAdditiveAction(LabyrinthDefine.eRelicAdditiveValueType _type)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Invasion relic targets are unsupported.");
		}

		[global::OpenPCR.Migration("7fd2d605-e127-46f1-88f9-a626e2e1d2bb")]
		public int CountRelicMark(int _markId)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Invasion relic marks are unsupported.");
		}
	}
}
