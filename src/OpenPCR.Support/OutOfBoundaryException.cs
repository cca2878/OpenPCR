using System;

namespace OpenPCR;

/// <summary>
/// 调用到了抽取边界之外的成员。
/// </summary>
/// <remarks>
/// 此入口超出当前支持的战斗范围。调用方应中止本场推演。
/// </remarks>
public sealed class OutOfBoundaryException : Exception
{
	/// <summary>被调用的成员，形如 <c>命名空间.类型.成员</c>。</summary>
	public string Member { get; }

	public OutOfBoundaryException(string member)
		: base($"{member} 不在当前支持的战斗范围内。")
	{
		Member = member;
	}
}
