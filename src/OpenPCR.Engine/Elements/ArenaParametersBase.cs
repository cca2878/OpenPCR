using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Elements
{
	public class ArenaParametersBase
	{
		public long BattleViewerId { get; set; }
		public int Seed { get; set; }
		public int SelectedEnemyIndex { get; set; }

		[global::OpenPCR.Migration("4c28df44-4902-4594-8618-88a6c691e72d")]
		public ArenaParametersBase()
		{
		}
	}
}
