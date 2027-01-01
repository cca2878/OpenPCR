using global::OpenPCR.DbStubs;
using System.Runtime.CompilerServices;

namespace Elements.Data
{
	public class MasterHatsuneDatabase : AbstractMasterDatabase
	{
		[global::OpenPCR.Migration("20356c0b-8f45-4ce6-af6a-3b1f3447fb8e")]
		public MasterHatsuneDatabase(DBProxy dbProxy)
		{ throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterHatsuneDatabase::.ctor (live SQLite database)"); }
		[global::OpenPCR.Migration("acc0d1d3-b6c0-4bcb-bf8f-1e73bcc26270")]
		public override void Unload()
		{ throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterHatsuneDatabase::Unload (live SQLite database)"); }
		[global::OpenPCR.Migration("11482d8c-27cc-467c-a5c0-e9dda0f49c91")]
		public override Query Query(string sql)
		{ throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterHatsuneDatabase::Query (live SQLite database)"); }
	}

}
