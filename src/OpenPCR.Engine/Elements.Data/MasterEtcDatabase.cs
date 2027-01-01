using global::OpenPCR.DbStubs;

namespace Elements.Data
{
	public class MasterEtcDatabase : AbstractMasterDatabase
	{
		private PreparedQuery _selectQuery_masterContentReleaseData;
		public MasterContentReleaseData masterContentReleaseData { get; private set; }

		[global::OpenPCR.Migration("0d5a0694-8599-4ccb-9642-b8afd1bb39ae")]
		public MasterEtcDatabase(DBProxy dbProxy)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterEtcDatabase::.ctor(OpenPCR.DbStubs.DBProxy): runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("e71ccca1-bba6-4dd3-9c80-60088baee974")]
		public PreparedQuery GetSelectQuery_ContentReleaseData()
		{
			if (_selectQuery_masterContentReleaseData != null)
				return _selectQuery_masterContentReleaseData;
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterEtcDatabase::GetSelectQuery_ContentReleaseData():OpenPCR.DbStubs.PreparedQuery: runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("04c4a6bf-d4ec-4da3-87be-0a542aea18cd")]
		public override Query Query(string sql)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterEtcDatabase::Query(System.String):OpenPCR.DbStubs.Query: runtime capability is unavailable.");
		}

		[global::OpenPCR.Migration("9f8c4c59-564b-4d9e-90e9-89f6ff32815c")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterEtcDatabase::Unload():System.Void");
		}
	}
}
