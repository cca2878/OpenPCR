using global::OpenPCR.DbStubs;
namespace Elements.Data
{
	public class MasterKnightEnhanceDatabase : global::Elements.Data.AbstractMasterDatabase
	{
		[global::OpenPCR.Migration("70c91174-c0cb-46aa-8bf6-88e39d462ca7")]
		public MasterKnightEnhanceDatabase(global::OpenPCR.DbStubs.DBProxy dbProxy)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterKnightEnhanceDatabase::.ctor (live SQLite database)");
		}

		[global::OpenPCR.Migration("ccf878cf-db61-4e60-9b43-92523946953d")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterKnightEnhanceDatabase::Unload (live SQLite database)");
		}

		[global::OpenPCR.Migration("94ff43fa-9d19-4bc8-b8d8-4b88ac12c372")]
		public override global::OpenPCR.DbStubs.Query Query(string sql)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterKnightEnhanceDatabase::Query (live SQLite database)");
		}
	}
}
