using global::OpenPCR.AnimKit;
using System;

namespace OpenPCR.AnimKit
{
	public class DrawOrderTimeline : Timeline
	{
		internal float[] frames;

		private int[][] drawOrders;

		[global::OpenPCR.ImplicitMigration("d106549b-fa9e-4531-8f86-6996e6f3a85b")]
		public int PropertyId => 134217728;

		[global::OpenPCR.Migration("6ed96472-b83e-4997-94e5-764becd5efb1")]
		public DrawOrderTimeline(int frameCount)
		{
			frames = new float[frameCount];
			drawOrders = new int[frameCount][];
		}

		[global::OpenPCR.Migration("2c70ed17-373b-459e-8270-34aa7a8f4369")]
		public void SetFrame(int frameIndex, float time, int[] drawOrder)
		{
			frames[frameIndex] = time;
			drawOrders[frameIndex] = drawOrder;
		}

		[global::OpenPCR.Migration("79898863-98c1-46be-9f8d-1f563772fff7")]
		public void Apply(Skeleton skeleton, float lastTime, float time, ExposedList<Event> firedEvents, float alpha, MixPose pose, MixDirection direction)
		{
			ExposedList<Slot> drawOrder = skeleton.drawOrder;
			ExposedList<Slot> slots = skeleton.slots;
			if (direction == MixDirection.Out && pose == MixPose.Setup)
			{
				Array.Copy(slots.Items, 0, drawOrder.Items, 0, slots.Count);
				return;
			}
			float[] array = frames;
			if (time < array[0])
			{
				if (pose == MixPose.Setup)
				{
					Array.Copy(slots.Items, 0, drawOrder.Items, 0, slots.Count);
				}
				return;
			}
			int num = ((!(time >= array[array.Length - 1])) ? (Animation.BinarySearch(array, time) - 1) : (array.Length - 1));
			int[] array2 = drawOrders[num];
			if (array2 == null)
			{
				drawOrder.Clear();
				int i = 0;
				for (int count = slots.Count; i < count; i++)
				{
					drawOrder.Add(slots.Items[i]);
				}
				return;
			}
			Slot[] items = drawOrder.Items;
			Slot[] items2 = slots.Items;
			int j = 0;
			for (int num2 = array2.Length; j < num2; j++)
			{
				items[j] = items2[array2[j]];
			}
		}
	}
}
