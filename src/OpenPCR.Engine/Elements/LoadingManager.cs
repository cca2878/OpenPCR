using System.Linq;
using global::OpenPCR.Foundation;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Elements.Data;
using global::OpenPCR.Runtime.Api;

namespace Elements
{
	public class LoadingManager : ManagerSingleton<LoadingManager>
	{
		private bool disableTips;

		[global::OpenPCR.Migration("148c9ab7-530d-4542-8710-6a5f4ddf61e3")]
		public LoadingManager()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.LoadingManager::.ctor() (loading-screen bootstrap)");
		}

		[global::OpenPCR.Migration("938c3c9b-8b56-4710-8fd8-86c9b6095d5f")]
		public void DisableTips()
		{
			disableTips = true;
		}
		[global::OpenPCR.Migration("fa6ce615-3b84-449b-b522-f4044179e241")]
		protected override void onInit() => throw new global::OpenPCR.OutOfBoundaryException("Elements.LoadingManager::onInit():System.Void (loading-screen bootstrap)");

	}
}
