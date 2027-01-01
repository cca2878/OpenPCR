using global::OpenPCR.Foundation;
using System.Collections.Generic;
using global::OpenPCR.DbStubs;

namespace Elements.Data
{
	public class MasterSpaceSchedule : AbstractMasterData
	{
		public class SpaceSchedule
		{

			[global::OpenPCR.Migration("f231f0c4-04dd-46af-9602-1cc0f4e44411")]
			public SpaceSchedule(int space_id = 0, string teaser_time = "", string start_time = "", string count_start_time = "", string count_end_time = "", string end_time = "", int sid = 0, int pre_story_id = 0)
			{
				throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSpaceSchedule+SpaceSchedule::.ctor (Space event data)");
			}
		}

		[global::OpenPCR.Migration("cf7181d8-ac77-4f1d-9157-c6144a1e5d70")]
		public MasterSpaceSchedule(MasterSpaceDatabase db) : base(db)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.MasterSpaceSchedule::MasterSpaceSchedule(Elements.MasterSpaceDatabase)");
		}

		[global::OpenPCR.Migration("b387e45e-9b8d-4a4f-b349-8be8bb580991")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.MasterSpaceSchedule::Unload()");
		}
	}
}
