using global::OpenPCR.AnimKit;
namespace OpenPCR.AnimKit
{
	public class ClippingAttachment : VertexAttachment
	{
		internal SlotData endSlot;

		[global::OpenPCR.Migration("116a218a-cae0-411d-82a6-7c30df58773e")]
		public ClippingAttachment(string name) : base(name)
		{
		}

		public SlotData EndSlot { [global::OpenPCR.Migration("d6662059-07b6-4b1f-ab33-d88f878b69a1")] get => endSlot; [global::OpenPCR.Migration("62e31900-7446-4042-a757-9073e2112152")] set => endSlot = value; }
	}
}
