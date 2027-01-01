using System.Collections.Generic;
using Elements.Battle.Core;
using Elements.Data;

namespace Elements
{
	public class UnitComponentRelicSkill : UnitComponentBase, ISingletonField
	{
		private List<RelicSkillData> relicSkillList = new List<RelicSkillData>();
		private List<RelicSkillData> execSkillList = new List<RelicSkillData>();
		private eRelicContentType relicContentType { get; set; }

		[global::OpenPCR.Migration("76987370-aa8e-4f15-bda8-931c555351f4")]
		public UnitComponentRelicSkill(UnitCtrl _unitController) : base(_unitController)
		{
		}

		[global::OpenPCR.Migration("f4dceaed-280b-4f30-94ea-c3b6e5dd3fa5")]
		public void Initialize(eBattleCategory _battleCategory)
		{
			if (!unitController.IsRelicEnemy) return;
			relicContentType = BattleDefine.ConvertBattleCategoryToRelicContentType(_battleCategory);
			if (relicContentType == eRelicContentType.INVASION) initializeInvasion();
			else if (relicContentType == eRelicContentType.LABYRINTH) initializeLabyrinth();
		}

		[global::OpenPCR.Migration("f19c2d9b-6fdd-46ac-badd-2ae0e4372785")]
		private void initializeLabyrinth()
		{
			var context = this.CreateSingletonTree().Get<LabyrinthTempData>();
			foreach (int group in global::OpenPCR.PreparedLabyrinthInputs.Require(context).ActiveEffectGroups)
				relicSkillList.Add(new RelicSkillData(unitController, group, relicContentType));
			initializeLabyrinthMark(context);
		}

		[global::OpenPCR.Migration("8120b81a-3512-4d53-8147-a8df46ffdd37")]
		private void initializeLabyrinthMark(LabyrinthTempData _labyrinthTempData)
		{
			foreach (int group in global::OpenPCR.PreparedLabyrinthInputs.Require(_labyrinthTempData).MarkEffectGroups)
				relicSkillList.Add(new RelicSkillData(unitController, group, relicContentType));
		}

		[global::OpenPCR.Migration("d84c82d8-df28-4598-b06c-d566a43bce38")]
		private void initializeInvasion()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Invasion relic skills are unsupported.");
		}

		[global::OpenPCR.Migration("4d6d6eaa-2e14-42d4-86f2-4993937e0f5d")]
		public void TryExec(float _passedTime)
		{
			for (int i = execSkillList.Count - 1; i >= 0; --i)
			{
				var data = execSkillList[i];
				data.TryExec(_passedTime);
				if (data.ExecSkillReaminCount == 0) execSkillList.RemoveAt(i);
			}
		}

		[global::OpenPCR.Migration("96063a7f-1d9e-4f51-bc1d-74988ac9cc25")]
		public void ResetExecedFlag()
		{
			execSkillList = new List<RelicSkillData>(relicSkillList);
			foreach (var data in execSkillList)
				data.ResetExecStatus();
		}
	}
}
