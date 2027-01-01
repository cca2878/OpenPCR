using System.Collections.Generic;
using System.Linq;
using Elements.Battle.Core;

namespace Elements
{
	public class ForceHitData
	{
		private List<int> actionValueList = new List<int>();
		public eActionType ActionType { get; private set; }
		private int remainingCount;
		[global::OpenPCR.ImplicitMigration("0c7f4317-b24f-4aa6-9c99-78e60aeabe92")]
		public bool CanUse => remainingCount > 0;

		[global::OpenPCR.Migration("7a3b9df5-2460-4fa7-8db0-02e86c769f9d")]
		public ForceHitData(eActionType _eActionType, List<int> _actionValueList, int _remainCounts)
		{
			ActionType = _eActionType;
			tryAddActionValueRange(_actionValueList);
			setRemainingCount(_remainCounts);
		}

		[global::OpenPCR.Migration("a167f981-57ea-4b55-bec2-75e991ad6b2e")]
		public bool IsEqualWithOtherData(ForceHitData _otherData)
		{
			return ActionType == _otherData.ActionType && actionValueList.Count == _otherData.actionValueList.Count
				&& actionValueList.OrderBy(value => value).SequenceEqual(_otherData.actionValueList.OrderBy(value => value));
		}

		[global::OpenPCR.Migration("c877d61e-c87e-41b7-a89a-02450318cd7e")]
		public bool Consume()
		{
			if (remainingCount <= 0) return false;
			return --remainingCount != 0;
		}

		[global::OpenPCR.Migration("f7d8047e-9ce2-4af0-80f1-5b75f3194fe4")]
		public bool ContainsActionValue(int _actionValue) => actionValueList.Contains(_actionValue);

		[global::OpenPCR.Migration("10c93e79-05ae-42de-a693-f7cb3770150a")]
		private bool tryAddActionValue(int _actionValue)
		{
			if (_actionValue == -1 || actionValueList.Contains(_actionValue)) return false;
			actionValueList.Add(_actionValue);
			return true;
		}

		[global::OpenPCR.Migration("6464c70f-e9ee-4e17-9fef-d330b9e88019")]
		private int tryAddActionValueRange(List<int> _actionValueList)
		{
			int added = 0;
			if (_actionValueList != null)
				foreach (int value in _actionValueList)
					if (tryAddActionValue(value)) ++added;
			return added;
		}

		[global::OpenPCR.Migration("1391d5b2-7ca0-42aa-8b22-723988947ae1")]
		private void setRemainingCount(int _count) => remainingCount = _count <= 0 ? int.MaxValue : _count;
	}
}
