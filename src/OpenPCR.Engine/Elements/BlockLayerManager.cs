using global::OpenPCR.UICompat;
using global::OpenPCR.Runtime.Api;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Elements
{
	public partial class BlockLayerManager : ManagerSingleton<BlockLayerManager>
	{

		public class eColliderType_DictComparer : IEqualityComparer<eColliderType>
		{


			[global::OpenPCR.Migration("fb36869c-bc74-4349-8463-24ba791a564c")]
			public bool Equals(eColliderType _x, eColliderType _y) => _x == _y;
			[global::OpenPCR.Migration("2389a4f8-7745-425f-946b-0a6f9fdf2184")]
			public int GetHashCode(eColliderType _obj) => (int)_obj;
		}

		public enum eColliderType
		{
			COMMON_MAIN,
			COMMON_SUB,
			TUTORIAL,
			CONTENT_RELEASE,
			LOAD,
			CONNECT,
			DIALOG,
			DOWNLOAD,
			BUTTON,
			NON_LOGIC,
			CLAN_BATTLE,
			GAME_EXIT,
			PERMISSION,
			COMMON_FRONT,
			MAX
		}

		public Dictionary<eColliderType, bool> depthDictionary = new Dictionary<eColliderType, bool>(new eColliderType_DictComparer())
		{
			{ eColliderType.COMMON_MAIN, false },
			{ eColliderType.COMMON_SUB, false },
			{ eColliderType.TUTORIAL, false },
			{ eColliderType.CONTENT_RELEASE, false },
			{ eColliderType.LOAD, false },
			{ eColliderType.CONNECT, false },
			{ eColliderType.DIALOG, true },
			{ eColliderType.DOWNLOAD, false },
			{ eColliderType.BUTTON, true },
			{ eColliderType.NON_LOGIC, true },
			{ eColliderType.CLAN_BATTLE, true },
			{ eColliderType.GAME_EXIT, true },
			{ eColliderType.PERMISSION, true },
			{ eColliderType.COMMON_FRONT, true }
		};
		private static readonly Vector2 BLOCK_COLLIDER_SIZE = new Vector2(4000f, 4000f);
		[SerializeField]
		private GameObject backObj;
		[SerializeField]
		private GameObject frontObj;
		[SerializeField]
		private UITexture backTexture;
		[SerializeField]
		private UITexture frontTexture;
		private BoxCollider[] colliderArray;
		[global::OpenPCR.Migration("0be115dc-7ff4-49cf-8120-697da7f55014")]
		public BlockLayerManager()
		{
		}


		[global::OpenPCR.Migration("6c5624bc-5bb3-4a4c-8258-4e6f5d277ab5")]
		public void SetEnabled(eColliderType _colliderType, bool _enable)
		{
			colliderArray[(int)_colliderType].enabled = _enable;
			bool flag = depthDictionary[_colliderType];
			bool active = false;
			if (_enable)
			{
				active = true;
			}
			else
			{
				for (int i = 0; i < (int)eColliderType.MAX; i++)
				{
					if (colliderArray[i].enabled && depthDictionary[(eColliderType)i] == flag)
					{
						active = true;
						break;
					}
				}
			}

			if (flag)
			{
				frontObj.SetActive(active);
			}
			else
			{
				backObj.SetActive(active);
			}
		}

		[global::OpenPCR.Migration("7cb3b836-3e38-4877-af2f-438ffee985b3")]
		public void SetBlockButton(bool _isEnabled)
		{
			SetEnabled(eColliderType.BUTTON, _isEnabled);
		}

		[global::OpenPCR.Migration("784f9854-dc58-4671-b199-3854a6f0114b")]
		protected override void onInit()
		{
			Func<UITexture, BoxCollider> createCollider = uiTexture =>
			{
				BoxCollider collider = uiTexture.gameObject.AddComponent<BoxCollider>();
				collider.size = new Vector3(BLOCK_COLLIDER_SIZE.x, BLOCK_COLLIDER_SIZE.y, 0f);
				collider.enabled = false;
				return collider;
			};
			colliderArray = new BoxCollider[(int)eColliderType.MAX];
			for (int i = 0; i < (int)eColliderType.MAX; i++)
				colliderArray[i] = createCollider(depthDictionary[(eColliderType)i] ? frontTexture : backTexture);
		}

		[global::OpenPCR.Migration("a0a9f7f1-5af3-463c-b642-5f7efea1e391")]
		public void SetBlockCommon(bool _isBlockEnable)
		{
			global::OpenPCR.Presentation.Noop();
		}
	}
}
