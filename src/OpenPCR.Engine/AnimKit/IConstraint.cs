using global::OpenPCR.AnimKit;
namespace OpenPCR.AnimKit
{
	[global::OpenPCR.Migration("0cf7d935-4d3f-42a0-abfc-052fe300b3ba")]
	public interface IConstraint : IUpdatable
	{
		int Order { get; }
	}
}
