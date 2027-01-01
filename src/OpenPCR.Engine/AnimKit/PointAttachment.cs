using global::OpenPCR.AnimKit;
using System;
namespace OpenPCR.AnimKit
{
	public class PointAttachment : Attachment
	{
		internal float x;
		internal float y;
		internal float rotation;

		[global::OpenPCR.Migration("652fcfd6-fa7b-498b-8152-05af493566e3")]
		public PointAttachment(string name) : base(name)
		{
		}
	}
}
