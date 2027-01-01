using System;
using System.Threading;
using OpenPCR.Runtime.Impl;

namespace Cysharp.Threading.Tasks
{
	/// <summary>Only the fire-and-forget loop awaiting Yield(Update, token). The first step runs inline.</summary>
	internal readonly struct UniTask
	{
		private readonly Func<bool> advance;
		private readonly CancellationToken token;

		public UniTask(Func<bool> advance, CancellationToken token)
		{
			this.token = token;
			this.advance = advance() && !token.IsCancellationRequested ? advance : null;
		}

		private bool Resume() => !token.IsCancellationRequested && advance();

		public void Forget()
		{
			if (advance != null) PreparedCoroutineOperations.ScheduleUpdate(Resume);
		}
	}
}
