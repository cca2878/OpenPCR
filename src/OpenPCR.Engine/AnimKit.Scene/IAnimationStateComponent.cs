using global::OpenPCR.AnimKit;
namespace OpenPCR.AnimKit.Scene
{
	[global::OpenPCR.Migration("39c032c5-2828-468c-bad7-017aaf770743")]
	public interface IAnimationStateComponent
	{
		AnimationState AnimationState { get; }
	}
}
