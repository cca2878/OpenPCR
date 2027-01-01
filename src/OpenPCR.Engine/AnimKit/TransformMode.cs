using System;

namespace OpenPCR.AnimKit
{
	[global::OpenPCR.Migration("2d9dabc8-6d79-4116-95c8-02cffa8518ae")]
	[Flags]
	public enum TransformMode
	{
		Normal = 0,
		OnlyTranslation = 7,
		NoRotationOrReflection = 1,
		NoScale = 2,
		NoScaleOrReflection = 6
	}
}
