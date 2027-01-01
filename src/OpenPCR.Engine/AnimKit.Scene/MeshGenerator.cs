using global::OpenPCR.AnimKit;
using global::OpenPCR.AnimKit.Scene;
using global::OpenPCR.Runtime.Api;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace OpenPCR.AnimKit.Scene
{
	[Serializable]
	public class MeshGenerator
	{
		[global::OpenPCR.Migration("32de26ba-5dca-446b-9506-90cbb82ac3ae")]
		[Serializable]
		[StructLayout(LayoutKind.Sequential)]
		public struct Settings
		{
			public bool useClipping;
			public float zSpacing;
			public bool pmaVertexColors;
			public bool tintBlack;
			public bool calculateTangents;
			public bool addNormals;
			public bool immutableTriangles;
		}

		public Settings settings = new Settings { useClipping = true, pmaVertexColors = true };
		[NonSerialized]
		private readonly ExposedList<Vector3> vertexBuffer = new ExposedList<Vector3>(4);
		[NonSerialized]
		private readonly ExposedList<Vector2> uvBuffer = new ExposedList<Vector2>(4);
		[NonSerialized]
		private readonly ExposedList<Color32> colorBuffer = new ExposedList<Color32>(4);
		[NonSerialized]
		private readonly ExposedList<ExposedList<int>> submeshes = new ExposedList<ExposedList<int>> { new ExposedList<int>(6) };
		[NonSerialized]
		private SkeletonClipping clipper = new SkeletonClipping();
		[NonSerialized]
		private float[] tempVerts = new float[8];
		[NonSerialized]
		private int[] regionTriangles = new int[] { 0, 1, 2, 2, 3, 0 };

		[global::OpenPCR.Migration("1f00d7c4-1e40-45eb-8908-78bd762df718")]
		public MeshGenerator()
		{
		}
	}
}
