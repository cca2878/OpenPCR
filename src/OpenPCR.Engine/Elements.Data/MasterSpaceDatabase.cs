using global::OpenPCR.DbStubs;
using System.Runtime.CompilerServices;

namespace Elements.Data
{
	public class MasterSpaceDatabase : AbstractMasterDatabase
	{
		[global::OpenPCR.Migration("a667ba89-db43-465c-ba9d-67694c0cb412")]
		public MasterSpaceDatabase(DBProxy dbProxy)
		{ throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSpaceDatabase::.ctor (live SQLite database)"); }
		[global::OpenPCR.Migration("4d5ec451-45e4-4662-8708-5123b82425b4")]
		public override void Unload()
		{ throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSpaceDatabase::Unload (live SQLite database)"); }
		[global::OpenPCR.Migration("ae8030f2-9c9e-4938-a5ff-d3851af00d79")]
		public override Query Query(string sql)
		{ throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSpaceDatabase::Query (live SQLite database)"); }
	}

}
