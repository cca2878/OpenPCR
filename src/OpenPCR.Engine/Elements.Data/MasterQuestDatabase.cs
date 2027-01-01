using global::OpenPCR.DbStubs;
using System.Runtime.CompilerServices;

namespace Elements.Data
{
	public class MasterQuestDatabase : AbstractMasterDatabase
	{

		private global::OpenPCR.DbStubs.PreparedQuery _selectQuery_masterRarity6QuestData;

		[global::OpenPCR.Migration("6ba99016-e6f2-4346-bf31-1db4ef73d35e")]
		public global::OpenPCR.DbStubs.PreparedQuery GetSelectQuery_Rarity6QuestData()
		{
			if (_selectQuery_masterRarity6QuestData != null) return _selectQuery_masterRarity6QuestData;
			throw new OpenPCR.OutOfBoundaryException("Elements.Data.MasterQuestDatabase::GetSelectQuery_Rarity6QuestData():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		private global::OpenPCR.DbStubs.PreparedQuery _indexedSelectQuery_rarity6QuestData_rarity6QuestId;

		[global::OpenPCR.Migration("65a1beb8-d882-4fc2-a0e6-b57a3fb7984b")]
		public global::OpenPCR.DbStubs.PreparedQuery GetSelectQueryWithIndex_Rarity6QuestData_Rarity6QuestId()
		{
			if (_indexedSelectQuery_rarity6QuestData_rarity6QuestId != null) return _indexedSelectQuery_rarity6QuestData_rarity6QuestId;
			throw new OpenPCR.OutOfBoundaryException("Elements.Data.MasterQuestDatabase::GetSelectQueryWithIndex_Rarity6QuestData_Rarity6QuestId():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("99426da1-4f54-4c64-b48f-2ac4355b1e5c")]
		public MasterQuestDatabase(DBProxy dbProxy)
		{ throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterQuestDatabase::.ctor(OpenPCR.DbStubs.DBProxy): runtime capability is unavailable."); }
		[global::OpenPCR.Migration("e805ad36-71dc-4705-b1f5-6fffd78ab9cf")]
		public override void Unload()
		{ throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterQuestDatabase::Unload():System.Void" + ": persistent SQLite runtime backend"); }
		[global::OpenPCR.Migration("e45d8e05-9ab8-45c8-b7ca-5f6d8306a4e4")]
		public override Query Query(string sql)
		{ throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterQuestDatabase::Query(System.String):OpenPCR.DbStubs.Query: runtime capability is unavailable."); }
	}

}
