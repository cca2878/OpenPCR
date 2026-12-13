using global::OpenPCR.Runtime.Api;
using global::OpenPCR.Runtime.Impl;
#nullable enable
using System;
using System.Runtime.CompilerServices;

namespace OpenPCR.Runtime.Impl
{

	/// <summary>
	/// Binds a managed Unity wrapper to the scene owner's opaque engine pointer. The owner supplies and clears the
	/// pointer at its real allocation/destruction boundaries; this API neither allocates engine objects nor synthesizes
	/// resources or lifecycle callbacks. Target player identity uses this pointer only for null/liveness tests.
	/// </summary>
	public static class EngineObjectIdentity
	{
		[UnsafeAccessor(UnsafeAccessorKind.Field, Name = "m_CachedPtr")]
		private static extern ref IntPtr CachedPtrField(global::OpenPCR.Runtime.Api.Object target);

		public static void Bind(object wrapper, IntPtr enginePointer)
		{
			if (wrapper is null) throw new ArgumentNullException(nameof(wrapper));
			if (wrapper is not global::OpenPCR.Runtime.Api.Object target) throw new ArgumentException("A target OpenPCR.Runtime.Api.Object wrapper is required.", "wrapper");
			CachedPtrField(target) = enginePointer;
			SceneScripting.StructureChanged(); // Liveness that scene validation and cached world reads check.
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
		internal static IntPtr ReadPointer(object wrapper)
		{
			if (wrapper is null) throw new ArgumentNullException(nameof(wrapper));
			if (wrapper is not global::OpenPCR.Runtime.Api.Object target) throw new ArgumentException("A target OpenPCR.Runtime.Api.Object wrapper is required.", "wrapper");
			return CachedPtrField(target);
		}
		public static void Unbind(object wrapper) => Bind(wrapper, IntPtr.Zero);
	}

}
