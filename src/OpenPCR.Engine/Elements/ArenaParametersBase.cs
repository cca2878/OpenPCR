using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Elements
{
	public class ArenaParametersBase
	{
		public long BattleViewerId { get; set; }
		public int Seed { get; set; }
		public int SelectedEnemyIndex { get; set; }

		public ArenaParametersBase()
		{
			throw new global::OpenPCR.MigrationPendingException("Elements.ArenaParametersBase::.ctor()", "body migration pending");
		}
	}
}
