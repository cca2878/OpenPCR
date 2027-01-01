using global::OpenPCR.AnimKit;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;

namespace OpenPCR.AnimKit
{
	public class Atlas : IEnumerable<AtlasRegion>, IEnumerable
	{
		private readonly List<AtlasPage> pages = new List<AtlasPage>();
		private List<AtlasRegion> regions = new List<AtlasRegion>();
		private TextureLoader textureLoader;

		[global::OpenPCR.Migration("86d7ae66-b6bf-4b71-96cf-4635bc11905f")]
		public Atlas(List<AtlasPage> pages, List<AtlasRegion> regions)
		{
			this.pages = pages;
			this.regions = regions;
			textureLoader = null;
		}

		[global::OpenPCR.Migration("8026c2b3-a950-44b2-aea5-0d7f745ff336")]
		public IEnumerator<AtlasRegion> GetEnumerator()
		{
			return regions.GetEnumerator();
		}

		[global::OpenPCR.Migration("ad389f8a-a9bd-4e24-8ea5-b5f152e88733")]
		IEnumerator IEnumerable.GetEnumerator()
		{
			return regions.GetEnumerator();
		}

		[global::OpenPCR.Migration("b1539703-6320-411c-9a6b-af25b11e0409")]
		public AtlasRegion FindRegion(string name)
		{
			int i = 0;
			for (int count = regions.Count; i < count; i++)
			{
				if (regions[i].name == name)
				{
					return regions[i];
				}
			}

			return null;
		}
	}
}
