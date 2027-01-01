using System;
using System.Runtime.CompilerServices;

namespace OpenPCR.AnimKit
{
	public class EventData
	{
		internal string name;

		[global::OpenPCR.ImplicitMigration("e785beae-7d23-447d-8330-1f2eb5bf2f29")]
		public string Name => name;

		[global::OpenPCR.Migration("915682b9-9e3f-4d95-81ab-6fd5553c4950")]
		public EventData(string name)
		{
			if (name == null)
			{
				throw new ArgumentNullException("name", "name cannot be null.");
			}

			this.name = name;
		}

		public string String { get; set; }
	}
}
