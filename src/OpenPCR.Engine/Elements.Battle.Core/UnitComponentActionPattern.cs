using System.Collections;
using System.Collections.Generic;
using global::OpenPCR.Foundation;
using Elements.Data;

namespace Elements.Battle.Core
{
	public class UnitComponentActionPattern : UnitComponentBase, IUnitComponent
	{
		public int ActionPatternIndex { get; private set; }
		public bool ActionPatternIsLoop { get; private set; }
		public int CurrentActionPatternId { get; private set; }
		public Dictionary<int, List<int>> ActionPatternDictionary { get; private set; }
		public Dictionary<int, List<int>> ActionPatternLoopDictionary { get; private set; }
		private int unitId { get; set; }
		private Dictionary<int, int> skillLevelDictionary { get; set; }
		private UnitComponentAbnormal componentAbnormal { get; set; }

		[global::OpenPCR.Migration("f8573b24-2dd9-4180-a798-1daaebe61a17")]
		public UnitComponentActionPattern(UnitCtrl _unitController, int _unitId, Dictionary<int, int> _skillLevelDictionary) : base(_unitController)
		{
			ActionPatternDictionary = new Dictionary<int, List<int>>();
			ActionPatternLoopDictionary = new Dictionary<int, List<int>>();
			skillLevelDictionary = _skillLevelDictionary;
			unitId = _unitId;
		}

		[global::OpenPCR.Migration("522b4424-49b0-4c38-91cf-adb6aa4c8fd3")]
		public void RegisterComponentSet(IUnitComponentContainer _container)
		{
			componentAbnormal = _container.ComponentAbnormal;
		}

		[global::OpenPCR.Migration("55bf33e9-169e-48d4-817f-a5083446aa87")]
		public void Setup(MasterUnitSkillData.UnitSkillData _skillData)
		{
			ActionPatternDictionary.Clear();
			ActionPatternLoopDictionary.Clear();
			int id = UnitUtility.GetDefaultActionPatternId(unitId);
			CreateAttackPattern(_skillData, id);
			CurrentActionPatternId = id;
		}

		[global::OpenPCR.Migration("2b655220-41f6-4835-acae-9008a7814b90")]
		public void CreateAttackPattern(MasterUnitSkillData.UnitSkillData _skillData, int _attackPatternId)
		{
			if (ActionPatternDictionary.ContainsKey(_attackPatternId))
				return;

			var pattern = ManagerSingleton<MasterDataManager>.Instance.masterUnitAttackPattern[_attackPatternId];
			var opening = new List<int>();
			for (int i = 0; i < pattern.loop_start - 1; i++)
				Append(opening, pattern.PatternList[i], false);
			ActionPatternDictionary.Add(_attackPatternId, opening);

			var loop = new List<int>();
			if (pattern.loop_start > 0)
			{
				for (int i = pattern.loop_start - 1; i < pattern.loop_end; i++)
				{
					int code = pattern.PatternList[i];
					if (code == 0) break;
					Append(loop, code, true);
				}
			}
			ActionPatternLoopDictionary.Add(_attackPatternId, loop);

			void Append(List<int> target, int code, bool inLoop)
			{
				if (code == 1)
				{
					target.Add(1);
					componentAbnormal.AttackWhenSilence = true;
					return;
				}

				int slot = code % 1000 - 1;
				switch (code / 1000)
				{
					case 1:
						{
							int main = _skillData.MainSkillIds[slot];
							int evolved = At(_skillData.MainSkillEvolutionIds, slot);
							int revolved = At(_skillData.MainSkillRevolutionIds, slot);
							if (skillLevelDictionary[main] == 0 && !Learned(evolved) && !Learned(revolved))
							{
								target.Add(1);
								return;
							}
							if (Learned(revolved))
								throw new global::OpenPCR.OutOfBoundaryException("REVOLUTION main skill in attack pattern");
							if (!Learned(evolved))
							{
								target.Add(main);
								return;
							}
							// Only a main skill in the loop changes the form inherited by summons.
							if (inLoop && slot == 0)
								unitController.MainSkill1EvolutionType = SkillDefine.eSkillEvolutionType.EVOLUTION;
							else if (inLoop && slot == 1)
								unitController.MainSkill2EvolutionType = SkillDefine.eSkillEvolutionType.EVOLUTION;
							target.Add(evolved);
							break;
						}
					case 2:
						{
							int evolved = At(_skillData.SpSkillEvolutionIds, slot);
							int revolved = At(_skillData.SpSkillRevolutionIds, slot);
							// SP levels may be set for inactive forms. The corresponding main skill selects the form.
							if (revolved != 0 && Learned(At(_skillData.MainSkillRevolutionIds, slot)))
								throw new global::OpenPCR.OutOfBoundaryException("REVOLUTION special skill in attack pattern");
							target.Add(evolved != 0 && Learned(At(_skillData.MainSkillEvolutionIds, slot))
								? evolved : _skillData.SpSkillIds[slot]);
							break;
						}
				}
			}

			bool Learned(int id) => id != 0 && skillLevelDictionary[id] != 0;
			static int At(List<int> ids, int slot) => ids.Count > slot ? ids[slot] : 0;
		}

		[global::OpenPCR.Migration("dde9feae-a2c8-4703-91fb-7bb563e0e588")]
		public void Reset()
		{
			int id = UnitUtility.GetDefaultActionPatternId(unitId);
			ActionPatternIndex = 0;
			CurrentActionPatternId = id;
			ActionPatternIsLoop = ActionPatternDictionary[id].Count == 0;
		}

		[global::OpenPCR.Migration("247c43f6-ba39-41bb-8e2c-9388fa25ee61")]
		public void ChangeAttackPattern(int _attackPatternId, int _spSkillLevel, float _limitTime = -1f)
		{
			int oldIndex = CurrentActionPatternId;
			CurrentActionPatternId = _attackPatternId;
			ActionPatternIndex = 0;
			ActionPatternIsLoop = ActionPatternDictionary[_attackPatternId].Count == 0;
			UnitActionController action = unitController.UnitActionController;
			List<Skill> specials = action.SpecialSkillList;
			List<int> fixedIds = unitController.LevelFixedSpSkillIdList;
			foreach (Skill skill in specials)
				if (!fixedIds.Contains(skill.SkillId))
					skill.SetLevel(_spSkillLevel);
			foreach (Skill skill in action.SpecialSkillEvolutionList)
				if (!fixedIds.Contains(skill.SkillId))
					skill.SetLevel(_spSkillLevel);
			foreach (Skill skill in action.SpecialSkillRevolutionList)
				if (!fixedIds.Contains(skill.SkillId))
					skill.SetLevel(_spSkillLevel);
			if (_limitTime > 0f)
				unitController.AppendCoroutine(updateChangeActionPattern(oldIndex, _limitTime), ePauseType.SYSTEM, unitController);
		}

		[global::OpenPCR.Migration("190544fd-e58d-4440-af58-b9878c0f997f")]
		private IEnumerator updateChangeActionPattern(int oldIndex, float limitTime)
		{
			float time = 0f;
			while (true)
			{
				time += unitController.DeltaTimeForPause;
				if (time > limitTime)
				{
					ActionPatternIndex = 0;
					CurrentActionPatternId = oldIndex;
					yield break;
				}

				yield return null;
			}
		}

		[global::OpenPCR.Migration("1c1b2d5d-1c2b-4bbf-a39d-513f1fc8f2a0")]
		public bool HasLoopPattern()
		{
			return ActionPatternLoopDictionary[CurrentActionPatternId].Count != 0;
		}

		[global::OpenPCR.Migration("29d158ff-ce4b-42b4-aa79-8d40b921c032")]
		public int GetSkillId()
		{
			return (ActionPatternIsLoop ? ActionPatternLoopDictionary : ActionPatternDictionary)[CurrentActionPatternId][ActionPatternIndex];
		}

		[global::OpenPCR.Migration("eb5e3cda-073f-4fd2-a4b9-88456edba88c")]
		public int MoveToNext()
		{
			int index = ActionPatternIndex;
			int result;
			if (ActionPatternIsLoop)
			{
				if (index + 1 < ActionPatternLoopDictionary[CurrentActionPatternId].Count)
				{
					result = ActionPatternLoopDictionary[CurrentActionPatternId][ActionPatternIndex + 1];
					ActionPatternIndex++;
					return result;
				}

				result = ActionPatternLoopDictionary[CurrentActionPatternId][0];
				ActionPatternIndex = 0;
				return result;
			}

			if (index + 1 >= ActionPatternDictionary[CurrentActionPatternId].Count)
			{
				result = ActionPatternLoopDictionary[CurrentActionPatternId][0];
				ActionPatternIsLoop = true;
				ActionPatternIndex = 0;
				return result;
			}

			result = ActionPatternDictionary[CurrentActionPatternId][ActionPatternIndex + 1];
			ActionPatternIndex++;
			return result;
		}

		[global::OpenPCR.Migration("c28266f6-7f69-428b-9471-eb2962ecd8d1")]
		public int GetFirstActionSkillId()
		{
			if (ActionPatternIsLoop || ActionPatternIndex != 0 || ActionPatternDictionary == null)
				return 0;
			if (ActionPatternDictionary[CurrentActionPatternId].Count == 0)
				return 0;
			return GetSkillId();
		}
	}
}
