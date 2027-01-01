using global::OpenPCR.AnimKit;
using System;
using System.Runtime.CompilerServices;

namespace Elements
{
	[Serializable]
	public class AttachmentChangeData
	{

		public int TargetIndex { get; set; }

		public global::OpenPCR.AnimKit.Attachment TargetAttachment { get; set; }

		public global::OpenPCR.AnimKit.Attachment AppliedAttachment { get; set; }

		public string TargetAttachmentName;
		public string AppliedAttachmentName;
		[global::OpenPCR.Migration("4b5a0e70-fdb5-4d54-9e53-9c356410eeb6")]
		public AttachmentChangeData()
		{
			TargetAttachmentName = string.Empty;
			AppliedAttachmentName = string.Empty;
		}
	}

}
