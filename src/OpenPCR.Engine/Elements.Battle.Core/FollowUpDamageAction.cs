using System.Collections.Generic;

namespace Elements.Battle.Core
{
	public class FollowUpDamageAction : ActionParameter
	{
		private enum eDamageType
		{
			PHYSICAL = 1,
			MAGIC = 2
		}

		[global::OpenPCR.Migration("84ea2b67-2d4b-412e-93f3-69246ea4022c")]
		public FollowUpDamageAction()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Follow-up damage (action_type 134)");
		}

		[global::OpenPCR.Migration("41b156b0-4d47-4469-a8e9-9e0b7fb00818")]
		public override void ExecAction(UnitCtrl _source, BasePartsData _target, int _num, UnitActionController _sourceActionController, Skill _skill, float _starttime, Dictionary<int, bool> _enabledChildAction, Dictionary<eValueNumber, double> _valueDictionary)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Follow-up damage (action_type 134)");
		}

		[global::OpenPCR.Migration("8a910069-f4cb-41c0-9fac-ba6a85365814")]
		public override void SetLevel(int _level)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Follow-up damage (action_type 134)");
		}
	}
}
