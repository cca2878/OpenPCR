using System.Collections.Generic;

namespace Elements
{
	public class ArenaParameters : ArenaParametersBase
	{
		public List<ArenaSearchOpponent> SearchOpponent;

		[global::OpenPCR.Migration("aef4e543-b929-4d0a-97a1-c2e44746ddc2")]
		public ArenaSearchOpponent GetSelectedSearchOpponent() => SearchOpponent[SelectedEnemyIndex];
		public ArenaParameters()
		{
			throw new OpenPCR.MigrationPendingException("Elements.ArenaParameters::.ctor()", "structure diagnostic remains after declaration migration");
		}
	}
}
