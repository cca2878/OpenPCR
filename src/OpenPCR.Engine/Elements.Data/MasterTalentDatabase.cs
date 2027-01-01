using global::OpenPCR.DbStubs;

namespace Elements.Data
{
	public class MasterTalentDatabase : AbstractMasterDatabase
	{
		private global::OpenPCR.DbStubs.PreparedQuery _indexedSelectQuery_talentFormationOverwrite_contentType_targetValue1;
		[global::OpenPCR.Migration("427b22ea-b302-4627-8bb8-80e03baa52ab")]
		public global::OpenPCR.DbStubs.PreparedQuery GetSelectQueryWithIndex_TalentFormationOverwrite_ContentType_TargetValue1()
		{
			if (_indexedSelectQuery_talentFormationOverwrite_contentType_targetValue1 != null)
				return _indexedSelectQuery_talentFormationOverwrite_contentType_targetValue1;
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterTalentDatabase::GetSelectQueryWithIndex_TalentFormationOverwrite_ContentType_TargetValue1(): Uncached Native SQLite prepared-query production requires the initialized master database connection.");
		}

		private PreparedQuery _indexedSelectQuery_unitTalent_unitId;
		[global::OpenPCR.Migration("9b3f9c44-b667-42b1-8561-68f4e50f922e")]
		public PreparedQuery GetSelectQueryWithIndex_UnitTalent_UnitId()
		{
			if (_indexedSelectQuery_unitTalent_unitId != null)
				return _indexedSelectQuery_unitTalent_unitId;
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterTalentDatabase::GetSelectQueryWithIndex_UnitTalent_UnitId():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		private PreparedQuery _selectQuery_masterUnitTalent;
		[global::OpenPCR.Migration("35549fb3-922a-4c3d-8ace-c327461c22d9")]
		public PreparedQuery GetSelectQuery_UnitTalent()
		{
			if (_selectQuery_masterUnitTalent != null)
				return _selectQuery_masterUnitTalent;
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterTalentDatabase::GetSelectQuery_UnitTalent():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		private global::OpenPCR.DbStubs.PreparedQuery _selectQuery_masterTalentFormationBonus;
		[global::OpenPCR.Migration("9056ae11-324e-43b5-a7f4-6179838d29ee")]
		public global::OpenPCR.DbStubs.PreparedQuery GetSelectQuery_TalentFormationBonus()
		{
			if (_selectQuery_masterTalentFormationBonus != null)
				return _selectQuery_masterTalentFormationBonus;
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterTalentDatabase::GetSelectQuery_TalentFormationBonus():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("fa5c6c10-8ed0-4e44-a2f3-83c96719a8b9")]
		public MasterTalentDatabase(DBProxy dbProxy)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterTalentDatabase::.ctor(OpenPCR.DbStubs.DBProxy): runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("a18c91a2-e1bb-462c-b710-91e1e88c0680")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterTalentDatabase::Unload():System.Void: database producer boundary");
		}

		[global::OpenPCR.Migration("91cb7b40-acc1-40fa-8843-fa392e5bd2c9")]
		public override Query Query(string sql)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterTalentDatabase::Query(System.String):OpenPCR.DbStubs.Query: runtime capability is unavailable.");
		}
	}
}
