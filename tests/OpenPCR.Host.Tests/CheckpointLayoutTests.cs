using System;
using OpenPCR.Host;

internal static class CheckpointLayoutTests
{
	internal static void Run(Action<bool, string> check)
	{
		// Capture validates the same inventory; a mismatch rejects every checkpoint of the build under test.
		string? failure = null;
		try { CheckpointStatics.ValidateInventory(CheckpointStatics.Candidates()); }
		catch (InvalidOperationException exception) { failure = exception.Message; }
		check(failure == null, $"Checkpoint static inventory does not match this build ({CheckpointStatics.LayoutFingerprint}): {failure}");
	}
}
