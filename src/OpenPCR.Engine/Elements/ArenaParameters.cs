using System.Collections.Generic;

namespace Elements
{
	public class ArenaParameters : ArenaParametersBase
	{
		public List<ArenaSearchOpponent> SearchOpponent;

		[global::OpenPCR.Migration("aef4e543-b929-4d0a-97a1-c2e44746ddc2")]
		public ArenaSearchOpponent GetSelectedSearchOpponent() => SearchOpponent[SelectedEnemyIndex];
		[global::OpenPCR.Migration("d250c463-68b2-4130-afff-83bb487e3293")]
		public ArenaParameters()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.ArenaParameters::.ctor() (arena search and ranking)");
		}
	}
}
