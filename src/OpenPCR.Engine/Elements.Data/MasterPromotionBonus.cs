using System.Collections.Generic;

namespace Elements.Data
{
	public class MasterPromotionBonus : AbstractMasterData
	{
		private MasterUnitDatabase _db;
		private Dictionary<ulong, MasterPromotionBonus.PromotionBonus> _lazyPrimaryKeyDictionary;
		private Dictionary<int, List<MasterPromotionBonus.PromotionBonus>> _dictionaryOfListWithUnitId;
		public class PromotionBonus
		{
			protected global::System.Int32 _unit_id;
			protected global::System.Int32 _promotion_level;
			protected global::System.Double _Hp;
			protected global::System.Double _Attack;
			protected global::System.Double _MagicAttack;
			protected global::System.Double _Defense;
			protected global::System.Double _MagicDefense;
			protected global::System.Double _Critical;
			protected global::System.Double _MagicCritical;
			protected global::System.Double _WaveHpRecovery;
			protected global::System.Double _WaveEnergyRecovery;
			protected global::System.Double _Dodge;
			protected global::System.Double _Penetration;
			protected global::System.Double _MagicPenetration;
			protected global::System.Double _LifeSteal;
			protected global::System.Double _HpRecoveryRate;
			protected global::System.Double _EnergyRecoveryRate;
			protected global::System.Double _EnergyReduceRate;
			protected global::System.Double _Accuracy;
			[global::OpenPCR.ImplicitMigration("0792f007-153c-485c-8026-ccf2a82caa36")]
			public global::System.Int32 unit_id => _unit_id;
			[global::OpenPCR.ImplicitMigration("9963f3a6-2871-4579-84b8-98077fc9616a")]
			public global::System.Int32 promotion_level => _promotion_level;
			[global::OpenPCR.ImplicitMigration("45604723-13de-4389-9db8-0194c54a61a7")]
			public global::System.Double MagicCritical => _MagicCritical;
			[global::OpenPCR.ImplicitMigration("0b5b29fb-7dbf-4d4e-851c-87f1ec34466e")]
			public global::System.Double WaveHpRecovery => _WaveHpRecovery;
			[global::OpenPCR.ImplicitMigration("9be40aa2-e145-4c00-af52-dd6f4e770bdc")]
			public global::System.Double WaveEnergyRecovery => _WaveEnergyRecovery;
			[global::OpenPCR.ImplicitMigration("d32cd491-3903-4759-9d5d-6985095cbd93")]
			public global::System.Double HpRecoveryRate => _HpRecoveryRate;
			[global::OpenPCR.ImplicitMigration("cf86ad9e-b8df-4d85-88c1-f4923e29725a")]
			public global::System.Double EnergyRecoveryRate => _EnergyRecoveryRate;
			[global::OpenPCR.ImplicitMigration("fed24165-5b96-4629-ab93-82bd71148aad")]
			public global::System.Double EnergyReduceRate => _EnergyReduceRate;
			[global::OpenPCR.Migration("421cf30b-c546-4717-af0d-32152fc4e2b5")]
			public PromotionBonus(int unit_id = 0, int promotion_level = 0, double Hp = 0, double Attack = 0, double MagicAttack = 0, double Defense = 0, double MagicDefense = 0, double Critical = 0, double MagicCritical = 0, double WaveHpRecovery = 0, double WaveEnergyRecovery = 0, double Dodge = 0, double Penetration = 0, double MagicPenetration = 0, double LifeSteal = 0, double HpRecoveryRate = 0, double EnergyRecoveryRate = 0, double EnergyReduceRate = 0, double Accuracy = 0)
			{
				_unit_id = unit_id;
				_promotion_level = promotion_level;
				_Hp = Hp;
				_Attack = Attack;
				_MagicAttack = MagicAttack;
				_Defense = Defense;
				_MagicDefense = MagicDefense;
				_Critical = Critical;
				_MagicCritical = MagicCritical;
				_WaveHpRecovery = WaveHpRecovery;
				_WaveEnergyRecovery = WaveEnergyRecovery;
				_Dodge = Dodge;
				_Penetration = Penetration;
				_MagicPenetration = MagicPenetration;
				_LifeSteal = LifeSteal;
				_HpRecoveryRate = HpRecoveryRate;
				_EnergyRecoveryRate = EnergyRecoveryRate;
				_EnergyReduceRate = EnergyReduceRate;
				_Accuracy = Accuracy;
			}
		}

		[global::OpenPCR.Migration("3fa05969-78c5-4440-aac0-939c8af4bf61")]
		public MasterPromotionBonus(MasterUnitDatabase db) : base(db)
		{
			_lazyPrimaryKeyDictionary = new Dictionary<ulong, PromotionBonus>();
			_dictionaryOfListWithUnitId = new Dictionary<int, List<PromotionBonus>>();
			_db = db;
		}
		[global::OpenPCR.Migration("7f30021b-b19e-44aa-abf3-a5169b8dc495")]
		public PromotionBonus Get(ulong key) => Get(unchecked((int)key), unchecked((int)(key >> 32)));
		[global::OpenPCR.Migration("cf4a1218-b3dd-43b4-8d3b-cd743ced24c8")]
		public PromotionBonus Get(int unit_id, int promotion_level)
		{
			ulong key = (uint)unit_id | ((ulong)(uint)promotion_level << 32);
			if (!_lazyPrimaryKeyDictionary.TryGetValue(key, out var value))
			{
				value = _db != null ? _SelectOne(unit_id, promotion_level) : null;
				_lazyPrimaryKeyDictionary[key] = value;
			}
			return value;
		}
		[global::OpenPCR.Migration("330ff6d0-87db-4cf5-84b1-4cf902d60224")]
		public bool HasKey(int unit_id, int promotion_level) => Get(unit_id, promotion_level) != null;
		[global::OpenPCR.Migration("e1f35c14-f365-4b7d-b575-5df840978a4c")]
		private PromotionBonus _SelectOne(int unit_id, int promotion_level)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterPromotionBonus._SelectOne: persistent MasterUnitDatabase growth-row production");
		}
		[global::OpenPCR.Migration("e734913e-3aa1-4a40-af42-075d9b792ce3")]
		public override void Unload()
		{
			_lazyPrimaryKeyDictionary = null;
			_dictionaryOfListWithUnitId = null;
		}
	}
}
