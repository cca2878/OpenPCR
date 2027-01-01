using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Elements.Battle.Core
{
	[StructLayout((LayoutKind)0, Pack = 1, Size = 16)]
	public struct PassiveActionValue
	{

		public double Value { get; set; }

		public double Percentage { get; set; }

	}
}
