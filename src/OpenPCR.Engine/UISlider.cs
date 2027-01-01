using global::OpenPCR.Runtime.Api;

namespace OpenPCR.UICompat
{
	public class UISlider : UIProgressBar
	{
		[global::OpenPCR.Migration("5655bff7-8b59-44cb-83d8-c6b05880dd44")]
		private enum Direction
		{
			Horizontal,
			Vertical,
			Upgraded
		}

		[SerializeField]
		private float rawValue = 1f;
		[SerializeField]
		private Direction direction = Direction.Upgraded;

		[global::OpenPCR.Migration("4245cdda-47ef-4137-9c22-6c8a629fdbff")]
		public UISlider()
		{
		}
	}
}
