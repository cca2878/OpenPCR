using System;
using System.Collections.Generic;
using System.Linq;
using Elements.Data;

namespace Elements.Battle.Core
{
	public class RelicSkillData
	{
		private Queue<(float execTime, Skill skill)> sortedSkillQueue;
		private Queue<(float execTime, Skill skill)> execSkillQueue = new Queue<(float execTime, Skill skill)>();
		private UnitCtrl unitController;
		private MasterDataManager masterDataManager;
		private MasterRelicActionExecTime masterRelicActionExecTime;
		private MasterSkillData masterSkillData;
		[global::OpenPCR.ImplicitMigration("d401f408-b5bc-473a-a6e8-c5f5345f366b")]
		public int ExecSkillReaminCount => execSkillQueue.Count;

		[global::OpenPCR.Migration("db4ff7c8-73f3-4698-8cc2-a4722c45e1d4")]
		public RelicSkillData(UnitCtrl _unitController, int _effectGroupId, eRelicContentType _relicContentType)
		{
			unitController = _unitController;
			masterDataManager = ManagerSingleton<MasterDataManager>.Instance;
			masterRelicActionExecTime = masterDataManager.masterRelicActionExecTime;
			masterSkillData = masterDataManager.masterSkillData;
			var controller = unitController.UnitActionController;
			var effects = getEffectIds(_effectGroupId, _relicContentType);
			var master = getRelicEffectMaster(_relicContentType);
			sortedSkillQueue = createSortedSkillList(effects, master, controller);
		}

		[global::OpenPCR.Migration("74620068-aafc-456a-b695-e622dc487425")]
		private Queue<(float, Skill)> createSortedSkillList(List<int> _effectIds, IMasterRelicEffect _relicEffectMaster, UnitActionController _actionController)
		{
			var timings = masterDataManager.masterRelicSkillExecTime;
			var skills = new List<(float execTime, Skill skill)>();
			for (int i = 0; i < _effectIds.Count; i++)
			{
				var effect = _relicEffectMaster.GetCommon(_effectIds[i]);
				if (effect.effect_type != (int)LabyrinthDefine.eRelicEffectType.BATTLE_SKILL) continue;
				var skill = new Skill();
				var data = masterSkillData.Get(effect.effect_value_1);
				global::OpenPCR.SkillInputValidation.RequireSlots(data.SkillId, data.ActionIds, data.DependedIds);
				skill.SkillId = data.SkillId;
				for (int j = 0; j < data.ActionDataList.Count; j++)
					skill.ActionParameters.Add(createActionParameter(data.ActionDataList[j]));
				_actionController.DependActionSolve(skill);
				_actionController.InitializeAction(skill);
				_actionController.ExecActionOnStart(skill);
				skill.SetLevel(effect.effect_value_2);
				var schedule = timings.GetListWithSkillIdOrderByIdAsc(skill.SkillId);
				for (int j = 0; j < schedule.Count; j++)
					addExecTimingListForSkill(ref skills, skill, schedule[j]);
			}
			return new Queue<(float, Skill)>(skills.OrderBy(value => value.execTime));
		}

		[global::OpenPCR.Migration("259cb404-b3f0-4e76-bdd4-0e8b74906554")]
		private void addExecTimingListForSkill(ref List<(float ExecTime, Skill Skill)> _skillTimingList, Skill _skill, MasterRelicSkillExecTime.RelicSkillExecTime _master)
		{
			_skillTimingList.Add(((float)_master.exec_time, _skill));
			if (_master.repeat_count != 0)
				throw new global::OpenPCR.OutOfBoundaryException($"Repeated relic skill timing is unsupported: skill_id={_master.skill_id}, repeat_count={_master.repeat_count}.");
		}

		[global::OpenPCR.Migration("d95076a7-abb9-4f4f-bd82-db6e55d26af0")]
		private List<int> getEffectIds(int _effectGroupId, eRelicContentType _relicContentType)
		{
			switch (_relicContentType)
			{
				case eRelicContentType.LABYRINTH:
					return masterDataManager.masterLabyrinthRelicEffectGroup.Get(_effectGroupId).EffectIdList;
				case eRelicContentType.INVASION:
					throw new global::OpenPCR.OutOfBoundaryException("Invasion relic effect groups are unsupported.");
				default:
					return new List<int>();
			}
		}

		[global::OpenPCR.Migration("c95b9381-e1cd-445a-8ddd-f45219db8d24")]
		private IMasterRelicEffect getRelicEffectMaster(eRelicContentType _type)
		{
			switch (_type)
			{
				case eRelicContentType.LABYRINTH:
					return masterDataManager.masterLabyrinthRelicEffect;
				case eRelicContentType.INVASION:
					throw new global::OpenPCR.OutOfBoundaryException("Invasion relic effects are unsupported.");
				default:
					return null;
			}
		}

		[global::OpenPCR.Migration("45816515-4974-453c-be55-1bb9da4247c3")]
		private ActionParameter createActionParameter(MasterSkillAction.SkillAction _action)
		{
			global::OpenPCR.SkillInputValidation.RequireAction(_action.action_id, _action.action_type, _action.action_detail_1, _action.action_value_3);
			var action = (ActionParameter)Activator.CreateInstance(SkillDefine.SkillActionTypeDictionary[(eActionType)_action.action_type]);
			action.TargetSort = (PriorityPattern)_action.target_type;
			action.TargetNth = _action.target_number;
			action.TargetNum = _action.target_count;
			action.TargetWidth = _action.target_range > 0 ? (float)_action.target_range : unitController.ComponentSearchArea.SearchAreaSize;
			action.ActionType = (eActionType)_action.action_type;
			action.ActionDetail1 = _action.action_detail_1;
			action.ActionDetail2 = _action.action_detail_2;
			action.ActionDetail3 = _action.action_detail_3;
			action.Value = new Dictionary<eValueNumber, double>(new eValueNumber_DictComparer())
			{
				{ eValueNumber.VALUE_1, _action.action_value_1 },
				{ eValueNumber.VALUE_2, _action.action_value_2 },
				{ eValueNumber.VALUE_3, _action.action_value_3 },
				{ eValueNumber.VALUE_4, _action.action_value_4 },
				{ eValueNumber.VALUE_5, _action.action_value_5 },
				{ eValueNumber.VALUE_6, _action.action_value_6 },
				{ eValueNumber.VALUE_7, _action.action_value_7 }
			};
			action.MasterData = _action;
			action.ActionEffectList = new List<NormalSkillEffect>();
			action.ExecTime = masterRelicActionExecTime.GetListWithActionIdOrderByIdAsc(_action.action_id).Select(value => (float)value.exec_time).ToArray();
			action.ActionWeightSum = action.ExecTime.Length;
			action.ActionExecTimeList = Enumerable.Repeat(new ActionExecTime(), action.ExecTime.Length).ToList();
			action.EffectType = eEffectType.NONE;
			action.ActionSubEffectList = new List<NormalSkillEffect>();
			action.DepenedActionId = _action.DependActionId;
			action.ActionId = _action.action_id;
			action.TargetList = new List<BasePartsData>();
			action.ActionChildrenIndexes = new List<int>();
			action.TargetAssignment = (eTargetAssignment)_action.target_assignment;
			action.Direction = (DirectionType)_action.target_area;
			return action;
		}

		[global::OpenPCR.Migration("9658056c-b40d-426c-9312-02d846be2d97")]
		public void TryExec(float _passedTime)
		{
			while (execSkillQueue.Count > 0 && BattleUtil.LessThanOrApproximately(execSkillQueue.Peek().execTime, _passedTime))
			{
				var skill = execSkillQueue.Dequeue().skill;
				unitController.UnitActionController.StartAction(skill.SkillId, skill);
			}
		}

		[global::OpenPCR.Migration("4a39b284-9814-43ce-9a8b-6f8f1b7dd48e")]
		public void ResetExecStatus()
		{
			execSkillQueue.Clear();
			execSkillQueue = new Queue<(float execTime, Skill skill)>(sortedSkillQueue);
		}
	}
}
