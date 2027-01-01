using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using OpenPCR.Host;

internal static class CheckpointLayoutTests
{
	private static class Storage<T> { public static T Value = default!; }

	private static Type Sample(string assembly, int major)
	{
		var name = new AssemblyName(assembly) { Version = new Version(major, 0, 0, 0) };
		return AssemblyBuilder.DefineDynamicAssembly(name, AssemblyBuilderAccess.RunAndCollect)
			.DefineDynamicModule("Fixture").DefineType("Example.Sample", TypeAttributes.Public).CreateType();
	}

	private static FieldInfo Field(Type argument) =>
		typeof(Storage<>).MakeGenericType(typeof(List<>).MakeGenericType(argument)).GetField(nameof(Storage<int>.Value))!;

	internal static void Run(Action<bool, string> check)
	{
		// Capture validates the same inventory; a mismatch rejects every checkpoint of the build under test.
		string? failure = null;
		try { CheckpointStatics.ValidateInventory(CheckpointStatics.Candidates()); }
		catch (InvalidOperationException exception) { failure = exception.Message; }
		check(failure == null, $"Checkpoint static inventory does not match this build ({CheckpointStatics.LayoutFingerprint}): {failure}");

		var sample = Sample("LayoutTest", 1);
		var field = Field(sample.MakeArrayType());
		string row = CheckpointStatics.Describe(field);
		check(row == CheckpointStatics.Describe(Field(Sample("LayoutTest", 2).MakeArrayType())),
			"Changing only the assembly version of a nested generic argument changed the layout.");
		check(row != CheckpointStatics.Describe(Field(Sample("OtherAssembly", 1).MakeArrayType())),
			"Types with the same name in different assemblies must remain distinct.");
		check(row != CheckpointStatics.Describe(Field(sample.MakeArrayType(2))), "Array rank was lost.");
		check(row != CheckpointStatics.Describe(Field(typeof(int[]))), "Generic argument type was lost.");

		bool rejected = false;
		try { CheckpointStatics.ValidateInventory(CheckpointStatics.Candidates().Append(field)); }
		catch (InvalidOperationException) { rejected = true; }
		check(rejected, "An unreviewed static field was accepted.");
	}
}
