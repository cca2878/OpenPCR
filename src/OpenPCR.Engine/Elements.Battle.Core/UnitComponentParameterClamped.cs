using System;
using Elements.Battle;

namespace Elements.Battle.Core
{
	public class UnitComponentParameterClamped
	{
		[global::OpenPCR.ImplicitMigration("b2f9f249-7a02-4e3d-881b-e0f61f6e8226")]
		public double WholeDamageCutPercentOrMin => Math.Max(0.0, (double)componentParameter.AdditionalWholeDamageCutPermyriad / 100.0);

		[global::OpenPCR.ImplicitMigration("f05b73c4-c66d-475d-ac6b-8d34e25855de")] public global::System.Int64 AtkZero => Math.Min(2000000000L, unchecked(Math.Max(0L, (long)componentParameter.Atk) + componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.ATK)));
		[global::OpenPCR.ImplicitMigration("5026fa7d-f176-4453-a938-4ffac293cbe8")] public global::System.Int64 MagicStrZero => Math.Min(2000000000L, unchecked(Math.Max(0L, (long)componentParameter.MagicStr) + componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.MAGIC_STR)));
		[global::OpenPCR.ImplicitMigration("c7fa741b-901a-4b13-99ea-62b2fa95d0b3")] public global::System.Int64 DefZero => Math.Min(2000000000L, unchecked(Math.Max(0L, (long)componentParameter.Def) + componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.DEF)));
		[global::OpenPCR.ImplicitMigration("314116f0-6115-4318-beb1-f6d9babf2597")] public global::System.Int64 MagicDefZero => Math.Min(2000000000L, unchecked(Math.Max(0L, (long)componentParameter.MagicDef) + componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.MAGIC_DEF)));
		[global::OpenPCR.ImplicitMigration("91c316a1-8ecd-47a7-91c4-9401d3ea00f5")] public global::System.Int64 DodgeZero => Math.Min(2000000000L, unchecked(Math.Max(0L, (long)componentParameter.Dodge) + componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.DODGE)));
		[global::OpenPCR.ImplicitMigration("108ab2e5-c4a1-4dd2-bb88-d4b380888d4c")] public global::System.Int64 AccuracyZero => Math.Min(2000000000L, unchecked(Math.Max(0L, (long)componentParameter.Accuracy) + componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.ACCURACY)));
		[global::OpenPCR.ImplicitMigration("7a0f2825-eb3b-4ca4-a12a-5aa9abf295d3")] public global::System.Int64 PhysicalCriticalZero => Math.Min(2000000000L, unchecked(Math.Max(0L, (long)componentParameter.PhysicalCritical) + componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.PHYSICAL_CRITICAL)));
		[global::OpenPCR.ImplicitMigration("fe69c5b0-db13-4658-a7b7-784637da3e1b")] public global::System.Int64 MagicCriticalZero => Math.Min(2000000000L, unchecked(Math.Max(0L, (long)componentParameter.MagicCritical) + componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.MAGIC_CRITICAL)));
		[global::OpenPCR.ImplicitMigration("c62caedc-2c33-4e23-9a7c-ed317779e882")] public global::System.Int64 LifeStealZero => Math.Min(2000000000L, unchecked(Math.Max(0L, (long)componentParameter.LifeSteal) + componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.LIFE_STEAL)));
		[global::OpenPCR.ImplicitMigration("86b088a9-0bd8-413a-982a-9ef5e8b62394")] public global::System.Int64 PhysicalPenetrateZero => Math.Min(2000000000L, Math.Max(0L, (long)componentParameter.PhysicalPenetrate));
		[global::OpenPCR.ImplicitMigration("e92d684b-3234-4865-a7ea-32b5e699ed17")] public global::System.Int64 MagicPenetrateZero => Math.Min(2000000000L, Math.Max(0L, (long)componentParameter.MagicPenetrate));
		[global::OpenPCR.ImplicitMigration("ff157167-1350-4ae2-b2e3-572aa7f93976")] public global::System.Int64 HpRecoveryRateZero => Math.Min(2000000000L, Math.Max(0L, (long)componentParameter.HpRecoveryRate));
		[global::OpenPCR.ImplicitMigration("ec9cea83-aa25-4a0d-98e9-15e392049523")] public global::System.Int64 EnergyReduceRateZero => Math.Min(2000000000L, Math.Max(0L, (long)componentParameter.EnergyReduceRate));
		[global::OpenPCR.ImplicitMigration("0b2d1f2f-621e-4915-9da1-4b71be0fe3db")] public global::System.Int64 AbnormalStateDodgeHitZero => Math.Min(2000000000L, Math.Max(0L, (long)componentParameter.AbnormalStateDodgeHit));
		[global::OpenPCR.ImplicitMigration("f7574e9b-2b0a-4e99-9d0e-19fcdb528df6")] public global::System.Int64 AbnormalStateDodgeResistZero => Math.Min(2000000000L, Math.Max(0L, (long)componentParameter.AbnormalStateDodgeResist));
		[global::OpenPCR.ImplicitMigration("f45f9506-3bc7-4735-b210-a0ab152ba585")] public global::System.Int64 TalentBonusEnhancePercentZero => Math.Min(2000000000L, Math.Max(0L, (long)componentParameter.TalentBonusEnhancePercent));
		[global::OpenPCR.ImplicitMigration("d6121498-463a-4fe2-b263-4954d68c48a5")] public global::System.Int64 AdditionalAttackEnhanceZero => Math.Min(2000000000L, Math.Max(0L, (long)componentParameter.AdditionalAttackEnhance));
		[global::OpenPCR.ImplicitMigration("6c389fbe-f185-48ac-8b75-c30ed563794a")] public global::System.Int64 BuffEnhanceZero => Math.Min(2000000000L, Math.Max(0L, (long)componentParameter.BuffEnhance));
		[global::OpenPCR.ImplicitMigration("555192bb-0400-464d-9c45-94a453c44b64")] public global::System.Int64 DebuffEnhanceZero => Math.Min(2000000000L, Math.Max(0L, (long)componentParameter.DebuffEnhance));
		[global::OpenPCR.ImplicitMigration("8f662048-cc6a-4659-a240-ddc48fdb6c76")] public global::System.Int64 HealEnhanceZero => Math.Min(2000000000L, Math.Max(0L, (long)componentParameter.HealEnhance));
		[global::OpenPCR.ImplicitMigration("67922c8c-168e-43ec-8b38-adc469b25285")] public global::System.Int64 TalentBonusPermyriadZero => Math.Min(2000000000L, Math.Max(0L, (long)componentParameter.AdditionalTalentBonusPermyriad));
		[global::OpenPCR.ImplicitMigration("32224dbc-3c29-45e0-bf9c-4165eaf93a22")] public global::System.Double EnergyChargeZero => Math.Min(2000000000d, Math.Max(0d, (double)componentParameter.EnergyCharge));

		public global::System.Int64 EnergyRecoveryRateZero
		{
			[global::OpenPCR.Migration("d995f9cd-4f33-4f15-a858-45adbd2284c5")]
			get
			{
				long value = Math.Min(2000000000L, unchecked(Math.Max(0L, (long)componentParameter.EnergyRecoveryRate) + componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.ENERGY_RECOVER_RATE)));
				return energyRecoveryRateMax == -1 ? value : Math.Min(value, (long)energyRecoveryRateMax);
			}
		}

		public long EnergyRecoveryRateZeroWithLimit
		{
			[global::OpenPCR.Migration("4891cf52-3e2d-4126-85df-497c48314a35")]
			get
			{
				var data = componentAbnormal.LimitEnergyRecoveryRateData;
				if (data != null && data.Enable)
					return Math.Min((long)EnergyRecoveryRateZero, BattleUtil.DoubleToLong(data.Value));
				return (long)EnergyRecoveryRateZero;
			}
		}

		public global::System.Single MoveSpeedOrMin
		{
			[global::OpenPCR.Migration("f3852134-71e0-49a8-94d2-422536b352c4")]
			get
			{
				float minimum = ignoreMinMoveSpeed ? 0f : 1f;
				float speed = (float)componentParameter.MoveSpeed;
				float value = (speed < 0f ? 0f : speed) + (float)componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.MOVE_SPEED);
				return minimum > value ? minimum : value;
			}
		}

		[global::OpenPCR.ImplicitMigration("86b92d92-fab2-41a2-8e31-005eab36a0ab")] public global::System.Int64 DefZeroForDamagedEnergy => Math.Min(2000000000L, unchecked(Math.Max(0L, (long)componentParameter.DefForDamagedEnergy) + componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.DEF)));
		[global::OpenPCR.ImplicitMigration("4b1de260-48b8-4724-97ce-f30f5506f902")] public global::System.Int64 MagicDefZeroForDamagedEnergy => Math.Min(2000000000L, unchecked(Math.Max(0L, (long)componentParameter.MagicDefForDamagedEnergy) + componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.MAGIC_DEF)));
		[global::OpenPCR.ImplicitMigration("ddf56254-b2af-44a0-ad42-e72ba89bbec7")] public global::System.Int64 ReceiveCriticalDamageRateOrMin => Math.Min(2000000000L, unchecked(Math.Max(50L, (long)componentParameter.ReceiveCriticalDamageRate) + componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.RECEIVE_CRITICAL_DAMAGE_RATE)));
		[global::OpenPCR.ImplicitMigration("88932086-fb3c-4be8-9293-6d73a2a70af7")] public global::System.Double PhysicalCriticalDamageRateOrMin => Math.Min(2000000000d, Math.Max(50d, ((double)(long)componentParameter.PhysicalCriticalDamageRate * 100d + (double)(long)componentParameter.PhysicalCriticalDamagePermyriad) / 100d) + (double)componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.PHYSICAL_CRITICAL_DAMAGE_RATE));
		[global::OpenPCR.ImplicitMigration("c60d7e4e-ed61-4e95-b4ca-b9f767d8e4ea")] public global::System.Double PhysicalReceiveDamagePercentOrMin => Math.Max(0d, (double)unchecked((long)componentParameter.AdditionalPhysicalReceiveDamagePercent + (long)componentParameter.AdditionalPhysicalAndMagicReceiveDamagePercent) + 100d);
		[global::OpenPCR.ImplicitMigration("c48bed0f-77d1-4e04-bf5d-d10484f14c95")]
		public global::System.Double PhysicalDamageUpPercentOrMin =>
			Math.Max(0d, (double)componentParameter.AdditionalPhysicalDamageUpPercent * 100d +
				(double)componentParameter.AdditionalPhysicalDamageUpPermyriad + (double)componentParameter.AdditionalWholeDamageUpPermyriad + 10000d) / 100d;
		[global::OpenPCR.ImplicitMigration("2c920c0d-38c4-4d2a-878b-9504947c3d62")] public global::System.Double MagicCriticalDamageRateOrMin => Math.Min(2000000000d, Math.Max(50d, ((double)(long)componentParameter.MagicCriticalDamageRate * 100d + (double)(long)componentParameter.MagicCriticalDamagePermyriad) / 100d) + (double)componentAbnormal.GetAdditionalBuffDictionary(BuffParamKind.MAGIC_CRITICAL_DAMAGE_RATE));
		[global::OpenPCR.ImplicitMigration("0def287a-3240-482d-951a-2179b50ecddf")] public global::System.Double MagicReceiveDamagePercentOrMin => Math.Max(0d, (double)unchecked((long)componentParameter.AdditionalMagicReceiveDamagePercent + (long)componentParameter.AdditionalPhysicalAndMagicReceiveDamagePercent) + 100d);
		[global::OpenPCR.ImplicitMigration("79e98c39-2389-481b-92c1-83ab6c83f22e")]
		public global::System.Double MagicDamageUpPercentOrMin =>
			Math.Max(0d, (double)componentParameter.AdditionalMagicDamageUpPercent * 100d +
				(double)componentParameter.AdditionalMagicDamageUpPermyriad + (double)componentParameter.AdditionalWholeDamageUpPermyriad + 10000d) / 100d;

		private int energyRecoveryRateMax { get; set; }
		private UnitComponentAbnormal componentAbnormal { get; set; }
		private UnitComponentParameter componentParameter { get; set; }
		private bool ignoreMinMoveSpeed { get; set; }

		[global::OpenPCR.Migration("3a961f89-a2a1-4a0c-ac20-b0136d0e1e57")]
		public UnitComponentParameterClamped(int _energyRecoverRateMax, bool _ignoreMinMoveSpeed)
		{
			energyRecoveryRateMax = _energyRecoverRateMax;
			ignoreMinMoveSpeed = _ignoreMinMoveSpeed;
		}

		[global::OpenPCR.Migration("d5907070-283f-405d-bbdd-f7d5b297ed68")]
		public void RegisterComponentSet(IUnitComponentContainer _container)
		{
			componentAbnormal = _container.ComponentAbnormal;
			componentParameter = _container.ComponentParameter;
		}

		[global::OpenPCR.Migration("b949d6df-19d0-4a33-906e-2ad92cfd1f07")]
		public float GetDodgeRate(long _accuracy)
		{
			long value = Math.Max(unchecked((long)DodgeZero - _accuracy), 0L);
			return (float)value / ((float)value + 100f);
		}
	}
}
