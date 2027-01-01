namespace Elements.Data
{
	public interface IRelicTempData
	{
		int GetTargetValueForGiveValueAdditiveAction(LabyrinthDefine.eRelicAdditiveValueType _type);
		int CountRelicMark(int _markId);
	}
}
