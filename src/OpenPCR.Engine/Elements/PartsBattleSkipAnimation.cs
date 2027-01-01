using global::OpenPCR.Runtime.Api;
using global::OpenPCR.Foundation;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Elements
{
	public class PartsBattleSkipAnimation : MonoBehaviour
	{
		[StructLayout((LayoutKind)0, Pack = 1, Size = 16)]
		private readonly struct Resource
		{
			public readonly eResourceId Id;
			public readonly long Index;
			[global::OpenPCR.Migration("32da9ca6-2ab9-4a1c-b721-5071609937bc")]
			public Resource(eResourceId _id, long _index)
			{
				Id = _id;
				Index = _index;
			}
		}
		private static readonly List<Resource> ANIMATION_RESOURCES = new List<Resource>
		{
			new Resource(eResourceId.BATTLE_SKIP_TEXTURE, 1L),
			new Resource(eResourceId.BATTLE_SKIP_TEXTURE, 2L),
			new Resource(eResourceId.BATTLE_SKIP_TEXTURE, 3L),
			new Resource(eResourceId.BATTLE_SKIP_TEXTURE, 4L)
		};
		public const float FLIP_INTERVAL_SECONDS = 0.7f;
		[global::OpenPCR.Migration("4c1a19ce-ec34-45d8-8204-8d856ed878ea")]
		public PartsBattleSkipAnimation()
		{
		}

		[global::OpenPCR.Migration("9407ddfe-298e-44d3-bf72-bf032f9473bb")]
		public void ShowAnimation(float _fadeSec = 0f, float _delaySec = 0f, Action _onFinished = null)
		{
			if (_onFinished != null)
				throw new global::OpenPCR.OutOfBoundaryException("PartsBattleSkipAnimation.ShowAnimation: callback requires client fade completion.");
		}

		[global::OpenPCR.Migration("28339e36-7beb-4469-a2d3-42597bb06fe9")]
		public void Load()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.PartsBattleSkipAnimation::Load():System.Void: periphery input member; behavior is supplied by the wiring phase");
		}
	}
}
