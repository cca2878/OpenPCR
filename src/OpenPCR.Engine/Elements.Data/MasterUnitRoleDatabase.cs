using global::OpenPCR.DbStubs;

namespace Elements.Data
{
	public class MasterUnitRoleDatabase : AbstractMasterDatabase
	{
		private PreparedQuery _selectQuery_masterUnitRoleData;
		[global::OpenPCR.Migration("dffa5432-fcdf-40af-8944-65d28adcb808")]
		public PreparedQuery GetSelectQuery_UnitRoleData()
		{
			if (_selectQuery_masterUnitRoleData != null)
				return _selectQuery_masterUnitRoleData;
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterUnitRoleDatabase::GetSelectQuery_UnitRoleData():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("4c1ce51f-d5f6-4c2c-8ae7-45c1c7fbee4c")]
		public MasterUnitRoleDatabase(DBProxy dbProxy)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterUnitRoleDatabase::.ctor(OpenPCR.DbStubs.DBProxy): runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("0f52f420-29b4-4986-9324-70fa21c26c77")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterUnitRoleDatabase::Unload(): SQLite provider lifecycle");
		}

		[global::OpenPCR.Migration("f1c2d6b3-cc71-42af-9019-b4d7321eeba1")]
		public override Query Query(string sql)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterUnitRoleDatabase::Query(System.String):OpenPCR.DbStubs.Query: runtime capability is unavailable.");
		}
	}
}
