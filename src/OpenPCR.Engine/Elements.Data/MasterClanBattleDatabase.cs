using global::OpenPCR.DbStubs;

namespace Elements.Data
{
	public class MasterClanBattleDatabase : AbstractMasterDatabase
	{
		[global::OpenPCR.Migration("e6480182-d294-4d86-897e-8222662a02bb")]
		public MasterClanBattleDatabase(DBProxy dbProxy)
		{
			// SQLite resource connection and prepared-query production are outside battle core.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterClanBattleDatabase::.ctor");
		}
		[global::OpenPCR.Migration("5765678a-8134-41f5-acf4-a652e7b50e0c")]
		public override Query Query(string sql)
		{
			// SQLite resource query production is outside battle core.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterClanBattleDatabase::Query");
		}
		[global::OpenPCR.Migration("a55f8a7b-5036-420e-88ed-e4033a373bbc")]
		public override void Unload()
		{
			// SQLite connection and query disposal belong to the resource producer.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterClanBattleDatabase::Unload");
		}
	}
}
