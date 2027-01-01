using global::OpenPCR.AnimKit;
namespace OpenPCR.AnimKit
{
	[global::OpenPCR.Migration("721b6df5-2a46-4746-9b31-3b908f1dd942")]
	public interface Timeline
	{
		int PropertyId { get; }

		void Apply(Skeleton skeleton, float lastTime, float time, ExposedList<Event> events, float alpha, MixPose pose, MixDirection direction);
	}
}
