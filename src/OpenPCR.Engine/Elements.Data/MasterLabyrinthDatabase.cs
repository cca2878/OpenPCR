using global::OpenPCR.DbStubs;
namespace Elements.Data
{
	public class MasterLabyrinthDatabase : global::Elements.Data.AbstractMasterDatabase
	{
		[global::OpenPCR.Migration("ab4722fd-fc65-4120-9d69-e1ec7fb92405")]
		public MasterLabyrinthDatabase(global::OpenPCR.DbStubs.DBProxy dbProxy)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterLabyrinthDatabase::.ctor (live SQLite database)");
		}

		[global::OpenPCR.Migration("74897c1c-2844-4122-b404-ab54a9d28601")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterLabyrinthDatabase::Unload (live SQLite database)");
		}

		[global::OpenPCR.Migration("2e022873-00b6-4915-8b18-f90840ba8367")]
		public override global::OpenPCR.DbStubs.Query Query(string sql)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterLabyrinthDatabase::Query (live SQLite database)");
		}
		private global::OpenPCR.DbStubs.PreparedQuery _selectQuery_masterLabyrinthSetting;

		[global::OpenPCR.Migration("07dc09dd-ef9a-4017-8ebe-0e2b7dc7118b")]
		public global::OpenPCR.DbStubs.PreparedQuery GetSelectQuery_LabyrinthSetting()
		{
			if (_selectQuery_masterLabyrinthSetting != null)
				return _selectQuery_masterLabyrinthSetting;
			// Native uncached branch creates a prepared SQL query through the live SQLite provider.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterLabyrinthDatabase::GetSelectQuery_LabyrinthSetting():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}
	}
}
