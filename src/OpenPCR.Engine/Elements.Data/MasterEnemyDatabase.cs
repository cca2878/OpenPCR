using global::OpenPCR.DbStubs;
using System.Runtime.CompilerServices;

namespace Elements.Data
{
	public class MasterEnemyDatabase : AbstractMasterDatabase
	{
		private PreparedQuery _selectQuery_masterEnemyEnableVoice;
		[global::OpenPCR.Migration("1f6d129b-7702-4fe2-baaf-92358ddebf29")]
		public PreparedQuery GetSelectQuery_EnemyEnableVoice()
		{
			if (_selectQuery_masterEnemyEnableVoice != null)
				return _selectQuery_masterEnemyEnableVoice;
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterEnemyDatabase::GetSelectQuery_EnemyEnableVoice():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		private global::OpenPCR.DbStubs.PreparedQuery _selectQuery_masterEnemyIgnoreSkillRf;
		[global::OpenPCR.Migration("cdbb49bd-ca44-40b2-97f6-835bf70f521c")]
		public global::OpenPCR.DbStubs.PreparedQuery GetSelectQuery_EnemyIgnoreSkillRf()
		{
			if (_selectQuery_masterEnemyIgnoreSkillRf != null)
				return _selectQuery_masterEnemyIgnoreSkillRf;
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterEnemyDatabase::GetSelectQuery_EnemyIgnoreSkillRf():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("380c58e5-10a5-4253-b226-6c3e19a75391")]
		public MasterEnemyDatabase(DBProxy dbProxy)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterEnemyDatabase::.ctor(OpenPCR.DbStubs.DBProxy): runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("f1f56fd8-e5a9-4a8b-9d34-fb10311a4526")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterEnemyDatabase::Unload():System.Void: Behavior implementation is not available.");
		}

		[global::OpenPCR.Migration("d26fd56e-48fe-4e9f-bcfb-f2dba7a75d8a")]
		public override Query Query(string sql)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterEnemyDatabase::Query(System.String):OpenPCR.DbStubs.Query: runtime capability is unavailable.");
		}
	}
}
