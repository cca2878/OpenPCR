using global::OpenPCR.Foundation;
using System.Collections.Generic;

namespace Elements.Battle.Core
{
	public class TranscendDamageAction : ActionParameter
	{
		[global::OpenPCR.Migration("0c688e09-199a-4c08-9e36-655c2dfe7c7f")]
		public TranscendDamageAction() : base()
		{
		}

		[global::OpenPCR.Migration("4a582451-c46c-4c9b-b26f-bb590c927a62")]
		public override void ExecActionOnStart(Skill _skill, UnitCtrl _source, UnitActionController _sourceActionController)
		{
			base.ExecActionOnStart(_skill, _source, _sourceActionController);
		}

		[global::OpenPCR.Migration("f536bc30-be81-4fa8-8cee-082571ca9dae")]
		public override void ExecAction(UnitCtrl _source, BasePartsData _target, int _num, UnitActionController _sourceActionController, Skill _skill, float _starttime, Dictionary<int, bool> _enabledChildAction, Dictionary<eValueNumber, double> _valueDictionary)
		{
			base.ExecAction(_source, _target, _num, _sourceActionController, _skill, _starttime, _enabledChildAction, _valueDictionary);
			AppendIsAlreadyExeced(_target.Owner, _num);
			var data = new TranscendDamageDataForSkillAction
			{
				Target = _target.Owner,
				TranscendLimit = _valueDictionary[eValueNumber.VALUE_3],
				TranscendRate = _valueDictionary[eValueNumber.VALUE_1] / 100.0,
				Timer = _valueDictionary[eValueNumber.VALUE_4]
			};
			data.StartTimer();
			var abnormal = _target.Owner.ComponentAbnormal;
			if (abnormal.TranscendDamageListForSkillAction.Count == 0)
				abnormal.OnChangeState.Call(eStateIconType.TRANSCEND_DAMAGE, true);
			abnormal.TranscendDamageListForSkillAction.Add(data);
		}

		[global::OpenPCR.Migration("144feb48-ea2d-41c0-843e-5c8806c1fecd")]
		public override void SetLevel(int _level)
		{
			base.SetLevel(_level);
			Value[eValueNumber.VALUE_1] = MasterData.action_value_1 + MasterData.action_value_2 * _level;
			Value[eValueNumber.VALUE_4] = MasterData.action_value_4 + MasterData.action_value_5 * _level;
		}
	}
}
