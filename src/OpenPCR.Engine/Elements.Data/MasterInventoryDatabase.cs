using global::OpenPCR.DbStubs;

namespace Elements.Data
{
	public class MasterInventoryDatabase : AbstractMasterDatabase
	{
		private PreparedQuery _selectQuery_masterExEquipmentData;
		[global::OpenPCR.Migration("8009a032-1299-4b96-aee7-0eea10ccd32f")]
		public PreparedQuery GetSelectQuery_ExEquipmentData()
		{
			if (_selectQuery_masterExEquipmentData != null)
				return _selectQuery_masterExEquipmentData;
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterInventoryDatabase::GetSelectQuery_ExEquipmentData():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		private global::OpenPCR.DbStubs.PreparedQuery _selectQuery_masterItemData;
		[global::OpenPCR.Migration("7282f5dc-2c98-420e-8e09-9063d671c7f9")]
		public global::OpenPCR.DbStubs.PreparedQuery GetSelectQuery_ItemData()
		{
			if (_selectQuery_masterItemData != null)
				return _selectQuery_masterItemData;
			throw new OpenPCR.OutOfBoundaryException("Elements.Data.MasterInventoryDatabase::GetSelectQuery_ItemData():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("40f5bd22-6cc4-4b12-a9a1-707c851ff60e")]
		public global::OpenPCR.DbStubs.Query GetSelectAllQuery_ItemData()
		{
			throw new OpenPCR.OutOfBoundaryException("Elements.Data.MasterInventoryDatabase::GetSelectAllQuery_ItemData():OpenPCR.DbStubs.Query: runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("280b87f7-83c4-4c2e-811a-167601d32557")]
		public MasterInventoryDatabase(global::OpenPCR.DbStubs.DBProxy dbProxy)
		{
			throw new OpenPCR.OutOfBoundaryException("Elements.Data.MasterInventoryDatabase::.ctor(OpenPCR.DbStubs.DBProxy): runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("973b511b-5e5c-44db-9d5d-93b1f10a0a30")]
		public override void Unload()
		{
			throw new OpenPCR.OutOfBoundaryException("Elements.Data.MasterInventoryDatabase::Unload():System.Void: persistent SQLite database lifecycle");
		}

		[global::OpenPCR.Migration("cda47bc1-0ef6-4b99-a29e-8d482e1b4123")]
		public override global::OpenPCR.DbStubs.Query Query(string sql)
		{
			throw new OpenPCR.OutOfBoundaryException("Elements.Data.MasterInventoryDatabase::Query(System.String):OpenPCR.DbStubs.Query: runtime capability is unavailable.");
		}
	}
}
