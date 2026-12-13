using System;
using System.Buffers;

namespace OpenPCR.Host;

/// <summary>
/// An <see cref="IBufferWriter{T}"/> over one <see cref="ArrayPool{T}.Shared"/> array. Decompressed prefab blobs are
/// written here and parsed from <see cref="WrittenSpan"/>, so reading them allocates no array of their size.
/// </summary>
internal sealed class PooledBufferWriter : IBufferWriter<byte>, IDisposable
{
	private byte[] buffer = Array.Empty<byte>();
	private int written;
	public ReadOnlySpan<byte> WrittenSpan => buffer.AsSpan(0, written);
	public void Advance(int count)
	{
		if ((uint)count > (uint)(buffer.Length - written)) throw new ArgumentOutOfRangeException(nameof(count));
		written += count;
	}
	public Memory<byte> GetMemory(int sizeHint = 0) { Reserve(sizeHint); return buffer.AsMemory(written); }
	public Span<byte> GetSpan(int sizeHint = 0) { Reserve(sizeHint); return buffer.AsSpan(written); }
	private void Reserve(int sizeHint)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(sizeHint);
		int needed = Math.Max(sizeHint, 1);
		if (buffer.Length - written >= needed) return;
		var next = ArrayPool<byte>.Shared.Rent(Math.Max(checked(written + needed), buffer.Length * 2));
		buffer.AsSpan(0, written).CopyTo(next);
		if (buffer.Length != 0) ArrayPool<byte>.Shared.Return(buffer);
		buffer = next;
	}
	public void Dispose()
	{
		if (buffer.Length != 0) ArrayPool<byte>.Shared.Return(buffer);
		buffer = Array.Empty<byte>(); written = 0;
	}
}
