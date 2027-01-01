using global::OpenPCR.DbStubs;

namespace Elements.Data
{
	public class MasterBywayQuestDatabase : AbstractMasterDatabase
	{
		private PreparedQuery _selectQuery_masterBywayBattleQuestData;
		[global::OpenPCR.Migration("511c48f4-d8f9-42e0-a431-5c1462602885")]
		public PreparedQuery GetSelectQuery_BywayBattleQuestData()
		{
			if (_selectQuery_masterBywayBattleQuestData != null)
				return _selectQuery_masterBywayBattleQuestData;
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterBywayQuestDatabase::GetSelectQuery_BywayBattleQuestData():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("d44af847-9029-498d-9928-f2af7e3c29ee")]
		public MasterBywayQuestDatabase(DBProxy dbProxy)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterBywayQuestDatabase::.ctor(OpenPCR.DbStubs.DBProxy): runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("85ace118-7f6b-4ae9-8328-20a2e408966b")]
		public override Query Query(string sql)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterBywayQuestDatabase::Query(System.String):OpenPCR.DbStubs.Query: runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("2580816d-c68d-46f9-84ec-333877849524")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterBywayQuestDatabase::Unload(): SQLite provider/query lifecycle");
		}
	}
}
