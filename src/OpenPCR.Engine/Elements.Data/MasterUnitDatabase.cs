using global::OpenPCR.DbStubs;
using System.Runtime.CompilerServices;

namespace Elements.Data
{
	public class MasterUnitDatabase : AbstractMasterDatabase
	{

		[global::OpenPCR.Migration("3974286d-4285-4cd3-a43e-a27ef9f9594e")]
		public MasterUnitDatabase(DBProxy dbProxy)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterUnitDatabase::.ctor(OpenPCR.DbStubs.DBProxy): runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("40073ba3-930d-4f7e-8765-958fcba653e8")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterUnitDatabase::Unload():System.Void");
		}

		[global::OpenPCR.Migration("48d4e4eb-4ad4-417f-b79e-c788790d941c")]
		public override Query Query(string sql)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterUnitDatabase::Query(System.String):OpenPCR.DbStubs.Query: runtime capability is unavailable.");
		}

		private PreparedQuery _selectQuery_masterCharaIdentity;
		[global::OpenPCR.Migration("9054246d-17c7-4efb-8bf3-e18dda17df1c")]
		public PreparedQuery GetSelectQuery_CharaIdentity()
		{
			if (_selectQuery_masterCharaIdentity != null)
				return _selectQuery_masterCharaIdentity;
			// Creating a live SQLite prepared query requires the external runtime database provider.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterUnitDatabase::GetSelectQuery_CharaIdentity():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		private PreparedQuery _selectQuery_masterExtraEffectUnitGroup;
		[global::OpenPCR.Migration("1af65f4d-119b-4b8e-a7b0-a85bf360b76b")]
		public PreparedQuery GetSelectQuery_ExtraEffectUnitGroup()
		{
			if (_selectQuery_masterExtraEffectUnitGroup != null)
				return _selectQuery_masterExtraEffectUnitGroup;
			// Creating a live SQLite prepared query requires the external runtime database provider.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterUnitDatabase::GetSelectQuery_ExtraEffectUnitGroup():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		private PreparedQuery _indexedSelectQuery_extraEffectUnitGroup_groupId;
		[global::OpenPCR.Migration("30ae7a76-26d9-467f-a225-c2d5aa8faac2")]
		public PreparedQuery GetSelectQueryWithIndex_ExtraEffectUnitGroup_GroupId()
		{
			if (_indexedSelectQuery_extraEffectUnitGroup_groupId != null)
				return _indexedSelectQuery_extraEffectUnitGroup_groupId;
			// Creating a live SQLite prepared query requires the external runtime database provider.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterUnitDatabase::GetSelectQueryWithIndex_ExtraEffectUnitGroup_GroupId():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		private PreparedQuery _selectQuery_masterReferenceCharaTypeGroup;
		[global::OpenPCR.Migration("f2e3dd89-e4fa-4c9e-8bd7-c5fb29f57424")]
		public PreparedQuery GetSelectQuery_ReferenceCharaTypeGroup()
		{
			if (_selectQuery_masterReferenceCharaTypeGroup != null)
				return _selectQuery_masterReferenceCharaTypeGroup;
			// Creating a live SQLite prepared query requires the external runtime database provider.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterUnitDatabase::GetSelectQuery_ReferenceCharaTypeGroup():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		private PreparedQuery _indexedSelectQuery_referenceCharaTypeGroup_groupId;
		[global::OpenPCR.Migration("68a35df4-18cb-462a-9446-1176d67eb7d7")]
		public PreparedQuery GetSelectQueryWithIndex_ReferenceCharaTypeGroup_GroupId()
		{
			if (_indexedSelectQuery_referenceCharaTypeGroup_groupId != null)
				return _indexedSelectQuery_referenceCharaTypeGroup_groupId;
			// Creating a live SQLite prepared query requires the external runtime database provider.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterUnitDatabase::GetSelectQueryWithIndex_ReferenceCharaTypeGroup_GroupId():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		private PreparedQuery _indexedSelectQuery_spBattleVoice_unitId;
		[global::OpenPCR.Migration("a4290d4f-7a24-4627-bba2-0b67163ef1a0")]
		public PreparedQuery GetSelectQueryWithIndex_SpBattleVoice_UnitId()
		{
			if (_indexedSelectQuery_spBattleVoice_unitId != null)
				return _indexedSelectQuery_spBattleVoice_unitId;
			// The native uncached path creates a prepared SQL query through the external runtime provider.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterUnitDatabase::GetSelectQueryWithIndex_SpBattleVoice_UnitId():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}
	}
}
