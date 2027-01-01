using global::OpenPCR.DbStubs;
namespace OpenPCR.DbStubs
{

	public unsafe class @Connection : global::System.IDisposable
	{


		[global::OpenPCR.Migration("258ca3c3-bd41-426f-ba46-497d2d684558")]
		public @Connection() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.DbStubs.Connection::.ctor()"); }


		[global::OpenPCR.Migration("cfadb6fd-176a-43e8-8f7b-601d5bf44d3a")]
		public virtual void @Dispose() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.DbStubs.Connection::Dispose():System.Void"); }
	}
}
namespace OpenPCR.DbStubs
{

	public unsafe class @DBProxy : global::OpenPCR.DbStubs.Connection
	{


		[global::OpenPCR.Migration("05a4903c-dec8-4805-a488-35dc9ceb617f")]
		public @DBProxy() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.DbStubs.DBProxy::.ctor()"); }
	}
}
namespace OpenPCR.DbStubs
{

	public unsafe class @PreparedQuery : global::OpenPCR.DbStubs.Query
	{


		[global::OpenPCR.Migration("90a0c454-1f35-4447-b03e-452b8faf9a86")]
		public @PreparedQuery(global::OpenPCR.DbStubs.Connection @conn, string @sql) : base(default(global::OpenPCR.DbStubs.Connection), default(string)) { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.DbStubs.PreparedQuery::.ctor(OpenPCR.DbStubs.Connection,System.String)"); }


		[global::OpenPCR.Migration("c057877b-5270-4f6a-8754-4396da89ee11")]
		public bool @BindInt(int @idx, int @iValue) { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.DbStubs.PreparedQuery::BindInt(System.Int32,System.Int32):System.Boolean"); }


		[global::OpenPCR.Migration("bf04368f-8717-4e43-832b-8c22be1adc01")]
		public bool @Reset() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.DbStubs.PreparedQuery::Reset():System.Boolean"); }
	}
}
namespace OpenPCR.DbStubs
{

	public unsafe class @Query : global::System.IDisposable
	{


		[global::OpenPCR.Migration("027747bc-b868-42e4-9efd-53b7ed1fb74a")]
		public @Query(global::OpenPCR.DbStubs.Connection @conn, string @sql) { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.DbStubs.Query::.ctor(OpenPCR.DbStubs.Connection,System.String)"); }


		[global::OpenPCR.Migration("59c707fd-af7c-49e9-acb4-99de3d2bd870")]
		public virtual void @Dispose() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.DbStubs.Query::Dispose():System.Void"); }


		[global::OpenPCR.Migration("acce4747-8ca0-4d27-a567-0ffbd6bbd340")]
		public bool @Step() { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.DbStubs.Query::Step():System.Boolean"); }


		[global::OpenPCR.Migration("522c60af-3f55-4e2d-a952-db37e95cba1b")]
		public int @GetInt(int @idx) { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.DbStubs.Query::GetInt(System.Int32):System.Int32"); }


		[global::OpenPCR.Migration("1de60683-f4e4-4fff-8761-7cf5d0bc3925")]
		public double @GetDouble(int @idx) { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.DbStubs.Query::GetDouble(System.Int32):System.Double"); }


		[global::OpenPCR.Migration("2a4ad246-5b59-4b4e-9274-8989d844ee45")]
		public string @GetText(int @idx) { throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.DbStubs.Query::GetText(System.Int32):System.String"); }
	}
}
