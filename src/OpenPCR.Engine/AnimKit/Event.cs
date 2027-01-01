using global::OpenPCR.AnimKit;
using System;
namespace OpenPCR.AnimKit
{
	public class Event
	{
		internal readonly EventData data;
		internal readonly float time;
		internal int intValue;
		internal float floatValue;
		internal string stringValue;

		[global::OpenPCR.ImplicitMigration("29f46b4f-8448-4cfe-823b-d7d5a49a1933")]
		public EventData Data => data;
		[global::OpenPCR.ImplicitMigration("e2e8e8fe-eeca-4189-a90e-4681f821b93b")]
		public float Time => time;
		public int Int { [global::OpenPCR.Migration("3e35c6b9-3de0-4df5-b279-ce924693900a")] get => intValue; [global::OpenPCR.Migration("e712939a-44b5-4573-b9d3-9d9d1ac3aeb0")] set => intValue = value; }
		public float Float { [global::OpenPCR.Migration("96b5c47e-c248-4998-a329-b6582fdc6839")] get => floatValue; [global::OpenPCR.Migration("0938a948-8ac6-402e-b48c-beb54efc43d5")] set => floatValue = value; }
		public string String { [global::OpenPCR.Migration("b73ff86f-06b1-4742-a2ab-28e20a48c1db")] get => stringValue; [global::OpenPCR.Migration("5d974bc8-844b-46c6-9f76-48de4b9826aa")] set => stringValue = value; }

		[global::OpenPCR.Migration("fa090a00-71cf-4d39-91a7-b1abfd01ed35")]
		public Event(float time, EventData data)
		{
			if (data == null)
			{
				throw new ArgumentNullException("data", "data cannot be null.");
			}

			this.time = time;
			this.data = data;
		}
	}
}
