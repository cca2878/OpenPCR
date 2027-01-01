using global::OpenPCR.Runtime.Api;
using System;
using System.Collections;
using System.Collections.Generic;
using Elements.Battle;

namespace Elements
{

	public partial class PartsBossTotalDamage : MonoBehaviour, ISingletonField
	{
		private enum eParticleType
		{
			COMBO,
			PATH,
			LARGE
		}

		private class eParticleType_DictComparer : IEqualityComparer<eParticleType>
		{


			[global::OpenPCR.Migration("0f60c1cf-8154-4342-93ea-cc0254c98fa2")]
			public bool Equals(eParticleType _x, eParticleType _y)
			{
				return _x == _y;
			}

			[global::OpenPCR.Migration("e147386c-0f07-4299-9b41-444359246f8f")]
			public int GetHashCode(eParticleType _obj)
			{
				return (int)_obj;
			}
		}

		private enum eNumSpriteType
		{
			NORMAL,
			EFFECT1,
			EFFECT2
		}

		private class eNumSpriteType_DictComparer : IEqualityComparer<eNumSpriteType>
		{


			[global::OpenPCR.Migration("0b04530d-55ec-4f47-8ca4-0ea1c4dce1c3")]
			public bool Equals(eNumSpriteType _x, eNumSpriteType _y)
			{
				return _x == _y;
			}

			[global::OpenPCR.Migration("ee832a91-324a-4bd7-b39d-d8bae2b7c277")]
			public int GetHashCode(eNumSpriteType _obj)
			{
				return (int)_obj;
			}
		}

		private class ParticleInfo
		{
			public GameObject ParticleObj;

			public ParticleSystem ParticleSystem;

			public bool InUse;

			[global::OpenPCR.Migration("02dcf82d-f69f-4b5d-91cb-9eae210762cc")]
			public ParticleInfo(GameObject _particleObj)
			{
				ParticleObj = _particleObj;
				InUse = false;
				if (_particleObj is null) return;
				ParticleSystem = _particleObj.GetComponentInChildren<ParticleSystem>();
				ParticleSystem.Stop(true);
			}

			[global::OpenPCR.Migration("a62a55f5-aa4e-4c33-a182-1c25929b84c2")]
			public void Play()
			{
				if (ParticleObj is not null) ParticleSystem.Play(true);
				InUse = true;
			}

			[global::OpenPCR.Migration("e8b70bce-b415-43d1-9867-a8271da47810")]
			public void Play(Vector3 pos)
			{
				if (ParticleObj is not null) ParticleObj.transform.position = pos;
				Play();
			}

			[global::OpenPCR.Migration("7cd97ee3-16cc-4432-95fc-b62699358d37")]
			public void Stop()
			{
				if (ParticleObj is not null) ParticleSystem.Stop(true);
				InUse = false;
			}
		}

		private const int TOTAL_DAMAGE_ICON_MIN_SIZE = 100;

		private const long TOTAL_DAMAGE_MAX = 99999999999L;

		private readonly Vector3 TRAINING_TEXT_SCALE;

		private long currentDamage;

		private Dictionary<eParticleType, List<ParticleInfo>> particlePool;

		private static readonly Dictionary<eNumSpriteType, List<string>> numSpriteNames;

		private static readonly WaitForSeconds COMBO_WAIT_TIME;

		private static readonly WaitForSeconds PATH_WAIT_TIME;

		private static readonly WaitForSeconds LARGE_NUM_SHOW_TIME;

		private static readonly WaitForSeconds LARGE_SHOW_TIME;

		private static readonly WaitForSeconds LARGE_WAIT_TIME;

		private static readonly Vector3 PATH_MOVE_GOAL_POS;

		private const float PATH_MOVE_TIME = 0.3f;

		private const int POOL_COUNT_COMBO_PARTICLE = 5;

		private const int POOL_COUNT_PATH_PARTICLE = 2;

		private const int POOL_COUNT_LARGE_PARTICLE = 2;

		private const float NUM_LABEL_DEFAULT_POS_X = -468.5f;

		private const float NUM_LABEL_INTERVAL_X = -9.625f;

		private static Yggdrasil<PartsBossTotalDamage> staticSingletonTree;

		private static IBattleCameraEffectForPartsBossTotalDamage staticBattleCameraEffect;

		[global::OpenPCR.ImplicitMigration("e42fb2b1-2993-4e32-9261-9c62b3a121d5")]
		protected IBattleCameraEffectForPartsBossTotalDamage battleCameraEffect => staticBattleCameraEffect;

		[global::OpenPCR.Migration("f4f9c391-d9a3-4745-83ad-9a857781ff2e")]
		public static void StaticRelease()
		{
			staticSingletonTree = null;
			staticBattleCameraEffect = null;
		}

		[global::OpenPCR.Migration("3d4616ac-1b9a-4f99-9052-f20e559304d5")]
		public void Init(long _currentDamage, bool _isRehearsal, bool _isTraining = false, bool _isInfinityHpMode = false)
		{
			SetDamage(_currentDamage);
		}

		[global::OpenPCR.Migration("06860fd9-aa7e-4926-a91e-0bc90f791d0c")]
		public void SetDamage(long _damage)
		{
			currentDamage = _damage;
		}

		[global::OpenPCR.Migration("d1c213fb-464a-43a8-aa5d-c8c029b8783f")]
		public void SetDamageNormal(long _damage)
		{
			if (gameObject.activeInHierarchy) playNormalEffect(_damage);
		}

		[global::OpenPCR.Migration("64f174af-2f19-4b2c-b9d6-14ccd60081f9")]
		public void SetDamageUB(long _damage, eDamageEffectType _effectType, UnitCtrl _unit = null, Vector3 _pos = default(Vector3))
		{
			if (!gameObject.activeInHierarchy) return;
			switch (_effectType)
			{
				case eDamageEffectType.LARGE:
					StartCoroutine(playLargeUBEffect(_damage, _unit, _pos));
					break;
				case eDamageEffectType.COMBO:
					playComboUBEffect(_damage);
					break;
				case eDamageEffectType.NORMAL:
					playNormalUBEffect(_damage);
					break;
			}
		}

		[global::OpenPCR.Migration("5dc62f7d-f394-46c9-94c4-bb88ab01c565")]
		private void playNormalEffect(long _damage)
		{
			currentDamage = _damage;
		}

		[global::OpenPCR.Migration("02a58c8f-4b3d-456d-8c9e-ad43dc8356fb")]
		private void playNormalUBEffect(long _damage)
		{
			currentDamage = _damage;
		}

		[global::OpenPCR.Migration("402fe1ee-2b9b-425a-a329-48b6d705766b")]
		private void playComboUBEffect(long _damage)
		{
			StartCoroutine(playParticle(getParticle(eParticleType.COMBO), COMBO_WAIT_TIME));
			currentDamage = _damage;
		}

		[global::OpenPCR.Migration("cc000b7b-5dc5-4cbd-a5ea-fa4d6488e513")]
		private IEnumerator playLargeUBEffect(long _damage, UnitCtrl _unit = null, Vector3 _pos = default(Vector3))
		{
			yield return LARGE_NUM_SHOW_TIME;
			currentDamage = Math.Max(currentDamage, _damage);
			// The header has no visual particle target. Its camera offset only positions the sprite.
			ParticleInfo path = getParticle(eParticleType.PATH);
			StartCoroutine(playParticle(path, PATH_WAIT_TIME, _pos));
			StartCoroutine(moveParticle(path, PATH_MOVE_TIME, _pos, PATH_MOVE_GOAL_POS));
			yield return LARGE_SHOW_TIME;
			StartCoroutine(playParticle(getParticle(eParticleType.LARGE), LARGE_WAIT_TIME));
		}

		[global::OpenPCR.Migration("ede31b18-f7b3-4baa-bed1-c225ef516b41")]
		private IEnumerator playParticle(ParticleInfo particle, WaitForSeconds wait)
		{
			particle.Play();
			yield return wait;
			particle.Stop();
		}

		[global::OpenPCR.Migration("852943f6-9949-4f73-bcb5-c8668b5e1b48")]
		private IEnumerator playParticle(ParticleInfo particle, WaitForSeconds wait, Vector3 pos = default(Vector3))
		{
			particle.Play(pos);
			yield return wait;
			particle.Stop();
		}

		[global::OpenPCR.Migration("56157435-f414-4147-8b73-041aca5af55d")]
		private IEnumerator moveParticle(ParticleInfo particle, float time, Vector3 fromPos, Vector3 toPos)
		{
			float now = time;
			_ = BattleManager.HeldRandom(-2f, 2f);
			while (now > 0f)
			{
				yield return null;
				now -= Time.deltaTime;
			}
		}

		[global::OpenPCR.Migration("c2d17823-e26d-4b3f-96c4-55dd19b615b7")]
		private ParticleInfo getParticle(eParticleType _particleType)
		{
			List<ParticleInfo> pool = particlePool[_particleType];
			for (int i = 0; i < pool.Count; i++)
			{
				ParticleInfo particle = pool[i];
				if (particle.InUse) continue;
				particle.InUse = true;
				return particle;
			}
			return poolParticle(_particleType);
		}

		[global::OpenPCR.Migration("f5990315-7af4-4278-90e8-f79d532722dd")]
		private ParticleInfo poolParticle(eParticleType _particleType)
		{
			// Host does not load the header's particle renderers. Each pool entry still owns
			// its active interval, including overlaps and the frame on which it becomes reusable.
			var particle = new ParticleInfo(null);
			particlePool[_particleType].Add(particle);
			return particle;
		}

		[global::OpenPCR.Migration("05310423-f1f6-45a0-a2d6-bcb5fba69a82")]
		public PartsBossTotalDamage()
		{
			TRAINING_TEXT_SCALE = new Vector3(0.9f, 1f, 1f);
			particlePool = new Dictionary<eParticleType, List<ParticleInfo>>(new eParticleType_DictComparer())
		{
			{
				eParticleType.COMBO,
				new List<ParticleInfo>()
			},
			{
				eParticleType.PATH,
				new List<ParticleInfo>()
			},
			{
				eParticleType.LARGE,
				new List<ParticleInfo>()
			}
		};
		}

		[global::OpenPCR.Migration("a494ee39-f31c-4ab9-bcdb-56a694726363")]
		static PartsBossTotalDamage()
		{
			numSpriteNames = new Dictionary<eNumSpriteType, List<string>>(new eNumSpriteType_DictComparer())
		{
			{
				eNumSpriteType.NORMAL,
				new List<string> { "battle_num_yellow_s_0", "battle_num_yellow_s_1", "battle_num_yellow_s_2", "battle_num_yellow_s_3", "battle_num_yellow_s_4", "battle_num_yellow_s_5", "battle_num_yellow_s_6", "battle_num_yellow_s_7", "battle_num_yellow_s_8", "battle_num_yellow_s_9" }
			},
			{
				eNumSpriteType.EFFECT1,
				new List<string> { "battle_ef_num_yellow_s_0", "battle_ef_num_yellow_s_1", "battle_ef_num_yellow_s_2", "battle_ef_num_yellow_s_3", "battle_ef_num_yellow_s_4", "battle_ef_num_yellow_s_5", "battle_ef_num_yellow_s_6", "battle_ef_num_yellow_s_7", "battle_ef_num_yellow_s_8", "battle_ef_num_yellow_s_9" }
			},
			{
				eNumSpriteType.EFFECT2,
				new List<string> { "battle_ef_num_white_s_0", "battle_ef_num_white_s_1", "battle_ef_num_white_s_2", "battle_ef_num_white_s_3", "battle_ef_num_white_s_4", "battle_ef_num_white_s_5", "battle_ef_num_white_s_6", "battle_ef_num_white_s_7", "battle_ef_num_white_s_8", "battle_ef_num_white_s_9" }
			}
		};
			COMBO_WAIT_TIME = new WaitForSeconds(0.5f);
			PATH_WAIT_TIME = new WaitForSeconds(0.3f);
			LARGE_NUM_SHOW_TIME = new WaitForSeconds(0.2f);
			LARGE_SHOW_TIME = new WaitForSeconds(0.3f);
			LARGE_WAIT_TIME = new WaitForSeconds(0.5f);
			PATH_MOVE_GOAL_POS = new Vector3(-480f, 296f, 0f);
			staticSingletonTree = null;
			staticBattleCameraEffect = null;
		}
	}

}
