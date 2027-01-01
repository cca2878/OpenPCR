using global::Elements;
using System.Collections;

namespace Elements.Battle
{
	[global::OpenPCR.Migration("e7b66882-a099-40e6-adcb-a712b02963e9")]
	public interface IBattleManagerForBattleAnimKitController
	{
		float DeltaTime { get; }

		bool IsPausingEffectSkippedInThisFrame { get; }

		void AddUnitSpineControllerList(BattleAnimKitController _unitSpineController);

		void AppendCoroutine(IEnumerator cr, ePauseType pauseType, UnitCtrl unit);

		void RemoveUnitSpineControllerList(BattleAnimKitController _unitSpineController);

		bool IsSkipping();
	}
}
