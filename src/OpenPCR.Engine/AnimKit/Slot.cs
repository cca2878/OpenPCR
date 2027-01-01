using global::OpenPCR.AnimKit;
using System;
namespace OpenPCR.AnimKit
{
	public class Slot
	{
		internal SlotData data;
		internal Bone bone;
		internal float r;
		internal float g;
		internal float b;
		internal float a;
		internal float r2;
		internal float g2;
		internal float b2;
		internal Attachment attachment;
		internal float attachmentTime;
		internal ExposedList<float> attachmentVertices = new ExposedList<float>();

		public Attachment Attachment
		{
			[global::OpenPCR.Migration("5a75ca17-195d-4b7f-ac01-c1af84202ef1")]
			get
			{
				if (data is global::OpenPCR.IPrunedPoseData)
					throw new global::OpenPCR.OutOfBoundaryException($"Spine.Slot.Attachment({data.name}) (attachment timelines omitted)");
				return attachment;
			}

			[global::OpenPCR.Migration("5dd6d8f7-80f6-464b-a7d7-09de82c9883d")]
			set
			{
				if (attachment != value)
				{
					attachment = value;
					attachmentTime = bone.skeleton.time;
					attachmentVertices.Clear(clearArray: false);
				}
			}
		}

		[global::OpenPCR.Migration("4de6411c-1958-47a4-844a-3fc3876f18f5")]
		public Slot(SlotData data, Bone bone)
		{
			if (data == null)
			{
				throw new ArgumentNullException("data", "data cannot be null.");
			}

			if (bone == null)
			{
				throw new ArgumentNullException("bone", "bone cannot be null.");
			}

			this.data = data;
			this.bone = bone;
			SetToSetupPose();
		}

		[global::OpenPCR.Migration("a8e82084-3dae-4b9f-8c92-e63785eb8fc4")]
		public void SetToSetupPose()
		{
			r = data.r;
			g = data.g;
			b = data.b;
			a = data.a;
			if (data.attachmentName == null)
			{
				Attachment = null;
				return;
			}

			attachment = null;
			Attachment = bone.skeleton.GetAttachment(data.index, data.attachmentName);
		}

		public float AttachmentTime
		{
			[global::OpenPCR.Migration("46371835-315e-446b-92ba-666d51d092a1")]
			get
			{
				if (data is global::OpenPCR.IPrunedPoseData)
					throw new global::OpenPCR.OutOfBoundaryException($"Spine.Slot.AttachmentTime({data.name}) (attachment timelines omitted)");
				return bone.skeleton.time - attachmentTime;
			}
			[global::OpenPCR.Migration("aca1922f-a567-4338-b2dd-4082abe324cf")]
			set { attachmentTime = bone.skeleton.time - value; }
		}
	}
}
