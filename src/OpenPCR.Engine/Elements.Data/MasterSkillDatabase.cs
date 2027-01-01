using global::OpenPCR.DbStubs;
using System.Runtime.CompilerServices;

namespace Elements.Data
{
	public class MasterSkillDatabase : AbstractMasterDatabase
	{
		private PreparedQuery _selectQuery_masterSpskillLvInitializeData;
		[global::OpenPCR.Migration("6b43daf9-fc2d-48a9-8189-7854582eee28")]
		public PreparedQuery GetSelectQuery_SpskillLvInitializeData()
		{
			if (_selectQuery_masterSpskillLvInitializeData != null)
				return _selectQuery_masterSpskillLvInitializeData;
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSkillDatabase::GetSelectQuery_SpskillLvInitializeData():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		private global::OpenPCR.DbStubs.PreparedQuery _indexedSelectQuery_unitSkillDataRf_rfSkillId;
		[global::OpenPCR.Migration("e7ae6376-b5ce-47c6-bbe7-8fccce78639c")]
		public global::OpenPCR.DbStubs.PreparedQuery GetSelectQueryWithIndex_UnitSkillDataRf_RfSkillId()
		{
			if (_indexedSelectQuery_unitSkillDataRf_rfSkillId != null)
				return _indexedSelectQuery_unitSkillDataRf_rfSkillId;
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSkillDatabase::GetSelectQueryWithIndex_UnitSkillDataRf_RfSkillId():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		private global::OpenPCR.DbStubs.PreparedQuery _indexedSelectQuery_unitSkillDataRf_skillId;
		[global::OpenPCR.Migration("b6679350-7d9a-4876-9be8-ab9f437ecf7a")]
		public global::OpenPCR.DbStubs.PreparedQuery GetSelectQueryWithIndex_UnitSkillDataRf_SkillId()
		{
			if (_indexedSelectQuery_unitSkillDataRf_skillId != null)
				return _indexedSelectQuery_unitSkillDataRf_skillId;
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSkillDatabase::GetSelectQueryWithIndex_UnitSkillDataRf_SkillId():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		private global::OpenPCR.DbStubs.PreparedQuery _selectQuery_masterUnitSkillDataRf;
		[global::OpenPCR.Migration("78bc68f1-c29d-472f-afef-8aa42cdd0be5")]
		public global::OpenPCR.DbStubs.PreparedQuery GetSelectQuery_UnitSkillDataRf()
		{
			if (_selectQuery_masterUnitSkillDataRf != null)
				return _selectQuery_masterUnitSkillDataRf;
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSkillDatabase::GetSelectQuery_UnitSkillDataRf():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("d15bd661-c180-4f1c-9022-2f4b5384bae7")]
		public MasterSkillDatabase(DBProxy dbProxy)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSkillDatabase::.ctor(OpenPCR.DbStubs.DBProxy): runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("dd7d30d6-3e3f-42ad-802e-4ba9bf842571")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSkillDatabase::Unload():System.Void");
		}

		[global::OpenPCR.Migration("4e97e2b5-30bf-4881-a966-da2efe7422f8")]
		public override Query Query(string sql)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSkillDatabase::Query(System.String):OpenPCR.DbStubs.Query: runtime capability is unavailable.");
		}

		private PreparedQuery _selectQuery_masterMetamorphose;
		[global::OpenPCR.Migration("21149418-691a-4445-a007-9f87137317a9")]
		public PreparedQuery GetSelectQuery_Metamorphose()
		{
			if (_selectQuery_masterMetamorphose != null)
				return _selectQuery_masterMetamorphose;
			// Creating a live SQLite prepared query requires the external runtime database provider.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSkillDatabase::GetSelectQuery_Metamorphose():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		private PreparedQuery _indexedSelectQuery_metamorphose_typeId;
		[global::OpenPCR.Migration("aa22f907-0d63-4acf-ac89-516d9922d741")]
		public PreparedQuery GetSelectQueryWithIndex_Metamorphose_TypeId()
		{
			if (_indexedSelectQuery_metamorphose_typeId != null)
				return _indexedSelectQuery_metamorphose_typeId;
			// Creating a live SQLite prepared query requires the external runtime database provider.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSkillDatabase::GetSelectQueryWithIndex_Metamorphose_TypeId():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}
	}
}
