using global::OpenPCR.Runtime.Api;
using Elements.Battle;

namespace Elements
{
	public class PartsHatsuneDefenseTimeGauge : MonoBehaviour, ISingletonField
	{
		private IBattleManagerForPartsBossGauge battleManager;


		[global::OpenPCR.Migration("2803dc71-c634-49ef-9964-b4bc8cd5250c")]
		private void Awake()
		{
			battleManager = this.CreateSingletonTree().Get<BattleManager>();
		}
	}
}
