using global::OpenPCR.AnimKit;
using global::OpenPCR.Runtime.Api;
using System;

namespace OpenPCR.AnimKit.Scene
{
	public class MeshRendererBuffers : IDisposable
	{
		internal readonly ExposedList<Material> submeshMaterials = new ExposedList<Material>();
		internal Material[] sharedMaterials = new Material[0];
		[global::OpenPCR.Migration("d7f69702-23ee-467e-b6eb-7112e65fb3fb")]
		public MeshRendererBuffers()
		{
		}

		[global::OpenPCR.Migration("6f9093d0-1a5f-40bb-b432-5c58730d4b05")]
		public void Dispose()
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AnimKit.Scene.MeshRendererBuffers::Dispose():System.Void");
		}
	}
}
