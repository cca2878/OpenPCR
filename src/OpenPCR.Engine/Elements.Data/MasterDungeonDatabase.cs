using global::OpenPCR.DbStubs;
namespace Elements.Data
{
	public class MasterDungeonDatabase : AbstractMasterDatabase
	{
		[global::OpenPCR.Migration("41360f5a-2326-4c90-81f8-8c6d877e23f6")]
		public MasterDungeonDatabase(global::OpenPCR.DbStubs.DBProxy dbProxy) : base()
		{
			throw new global::OpenPCR.OutOfBoundaryException("MasterDungeonDatabase.ctor: outside guild/training data production");
		}

		[global::OpenPCR.Migration("9ef0e9ad-6f7a-4f13-b407-b993ab1c2710")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("MasterDungeonDatabase.Unload: outside guild/training data production");
		}

		[global::OpenPCR.Migration("7ab081a9-782f-4821-9959-65beef030f7b")]
		public override global::OpenPCR.DbStubs.Query Query(string sql)
		{
			throw new global::OpenPCR.OutOfBoundaryException("MasterDungeonDatabase.Query: outside guild/training data production");
		}
	}
}
