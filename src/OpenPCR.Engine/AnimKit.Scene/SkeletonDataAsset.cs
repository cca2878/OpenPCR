using global::OpenPCR.AnimKit.Scene;
using global::OpenPCR.Runtime.Api;
using System;
using System.IO;
using Elements;
using System.Collections.Generic;

namespace OpenPCR.AnimKit.Scene
{
	public class SkeletonDataAsset : ScriptableObject
	{
		public AtlasAsset[] atlasAssets = new AtlasAsset[0];
		public float scale = 0.01f;
		public string[] fromAnimation = new string[0];
		public string[] toAnimation = new string[0];
		public float[] duration = new float[0];
		public float defaultMix;
		private float skeletonDataScale = 1f;

		[global::OpenPCR.Migration("86cf8c72-85fb-473f-a887-81b5cfb5f505")]
		public SkeletonDataAsset()
		{
			throw new global::OpenPCR.OutOfBoundaryException("OpenPCR.AnimKit.Scene.SkeletonDataAsset::.ctor()");
		}
	}
}
