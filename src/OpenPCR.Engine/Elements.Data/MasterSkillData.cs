using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using global::OpenPCR.DbStubs;

namespace Elements.Data
{
	public class MasterSkillData : AbstractMasterData
	{
		[global::OpenPCR.ImplicitMigration("7c2e5a55-505a-4b16-b966-abe3adae28e7")]
		public SkillData this[int skill_id] => Get(skill_id);

		[global::OpenPCR.Migration("d6dbf467-2f2c-4e97-99b4-9fee0397d2af")]
		public SkillData Get(int skill_id)
		{
			SkillData value = null;
			if (!_lazyPrimaryKeyDictionary.TryGetValue(skill_id, out value))
			{
				value = _db != null ? _SelectOne(skill_id) : null;
				_lazyPrimaryKeyDictionary[skill_id] = value;
			}
			return value;
		}

		[global::OpenPCR.Migration("943495e5-f5eb-4849-8d7b-f8e152a78b55")]
		private SkillData _SelectOne(int skill_id)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSkillData._SelectOne: persistent Master database resource row production");
		}

		public class SkillData
		{

			public global::System.Collections.Generic.List<System.Int32> ActionIds { get; private set; }
			public List<int> DependedIds { get; private set; }
			public bool nameIsNull { get; private set; }
			private MasterDataManager masterDataMng = Elements.ManagerSingleton<MasterDataManager>.Instance;

			public global::System.Int32 skill_id { [global::OpenPCR.Migration("a6b87bda-7f34-4a40-a0c0-8ab1c319e33b")] get => _skill_id; }
			public global::System.String name { [global::OpenPCR.Migration("427512e0-f26d-4a7a-a9b5-829ad4b81b16")] get => _name; }

			public global::System.Int32 SkillId
			{
				[global::OpenPCR.Migration("25ee1da6-ac67-49d7-ab18-773985869272")]
				get => (int)skill_id;
			}

			public global::System.String Name
			{
				[global::OpenPCR.Migration("efe47c18-545e-4add-9e0b-cde908992479")]
				get => (string)name;
			}

			public global::System.Collections.Generic.List<Elements.Data.MasterSkillAction.SkillAction> ActionDataList { get; set; }

			public global::System.Int32 skill_area_width
			{
				[global::OpenPCR.Migration("32e2e866-ccd5-4266-b479-81608b5d541a")]
				get => _skill_area_width;
			}

			public global::System.Double skill_cast_time
			{
				[global::OpenPCR.Migration("e7c36c12-a91e-4a96-82df-ed03d0c7409f")]
				get => _skill_cast_time;
			}

			public global::System.Double boss_ub_cool_time
			{
				[global::OpenPCR.Migration("1b64539d-062a-4902-a933-8760d0e3b311")]
				get => _boss_ub_cool_time;
			}

			public global::System.Int32 icon_type
			{
				[global::OpenPCR.Migration("87d51b92-5ca0-45b7-b3e3-1b0afc80a32e")]
				get => _icon_type;
			}

			[global::OpenPCR.ImplicitMigration("11382726-a3e2-4816-9577-2f7d46ae7fec")]
			public int action_1 => _action_1;
			[global::OpenPCR.ImplicitMigration("2ac27d46-c148-40a3-8898-32c5816be1d3")]
			public int action_2 => _action_2;
			[global::OpenPCR.ImplicitMigration("4f31ea3c-c208-4d93-bfad-ee0d78acf3d9")]
			public int action_3 => _action_3;
			[global::OpenPCR.ImplicitMigration("c02f99ce-7ed4-4903-a588-c494b29835f6")]
			public int action_4 => _action_4;
			[global::OpenPCR.ImplicitMigration("00d25fbc-abe4-4972-a82c-f3e13b698331")]
			public int action_5 => _action_5;
			[global::OpenPCR.ImplicitMigration("07464ae1-bac2-4558-98e1-6165c1f7d6af")]
			public int action_6 => _action_6;
			[global::OpenPCR.ImplicitMigration("be5a157c-70bd-448c-a9bc-bec47647b5ee")]
			public int action_7 => _action_7;
			[global::OpenPCR.ImplicitMigration("d915f697-1a20-4138-810e-c9249419d297")]
			public int action_8 => _action_8;
			[global::OpenPCR.ImplicitMigration("9c699c5b-cc86-45e8-bd64-a5d42e7110b9")]
			public int action_9 => _action_9;
			[global::OpenPCR.ImplicitMigration("012c9aab-a15c-4bc6-acf3-4f83f5816d41")]
			public int action_10 => _action_10;
			[global::OpenPCR.ImplicitMigration("19dc15c6-96b6-4678-a793-00c32eefac97")]
			public int action_11 => _action_11;
			[global::OpenPCR.ImplicitMigration("fc198a5f-43b4-40e5-8db4-d8a6a6948aed")]
			public int action_12 => _action_12;
			[global::OpenPCR.ImplicitMigration("20e06e4a-6826-414a-88b2-9316fb3bc686")]
			public int action_13 => _action_13;
			[global::OpenPCR.ImplicitMigration("b040fa7c-4ba3-49af-b61b-007d63c70e11")]
			public int action_14 => _action_14;
			[global::OpenPCR.ImplicitMigration("33ce659b-e2ad-41a4-9be8-52ebd39ae8f8")]
			public int action_15 => _action_15;
			[global::OpenPCR.ImplicitMigration("f7af28bd-589a-4144-9f07-fe1b2481e9fc")]
			public int action_16 => _action_16;
			[global::OpenPCR.ImplicitMigration("036f51d7-20ee-4061-93fc-a2022d6c21e6")]
			public int action_17 => _action_17;
			[global::OpenPCR.ImplicitMigration("b8468f42-f16f-448a-8bd7-46dfbbb5aaba")]
			public int action_18 => _action_18;
			[global::OpenPCR.ImplicitMigration("2e14e325-72cb-4e40-9a3f-7fe215c69bd4")]
			public int action_19 => _action_19;
			[global::OpenPCR.ImplicitMigration("1ec76b43-2cd6-4e80-bb3c-613c2c5e8224")]
			public int action_20 => _action_20;
			[global::OpenPCR.ImplicitMigration("bf2c5f80-d35f-4e0f-b206-32c77289452e")]
			public int depend_action_1 => _depend_action_1;
			[global::OpenPCR.ImplicitMigration("ab2ff022-ffbf-427a-9ab6-278af249df25")]
			public int depend_action_2 => _depend_action_2;
			[global::OpenPCR.ImplicitMigration("3e9374e8-be07-4be8-bb34-1adf8098e746")]
			public int depend_action_3 => _depend_action_3;
			[global::OpenPCR.ImplicitMigration("6b9de861-ce87-453c-9280-815fa8a2bc4e")]
			public int depend_action_4 => _depend_action_4;
			[global::OpenPCR.ImplicitMigration("e91f2fe5-818e-42c1-af00-12491c1e02a1")]
			public int depend_action_5 => _depend_action_5;
			[global::OpenPCR.ImplicitMigration("afc24be1-50e9-47c1-ac05-da14398dc44e")]
			public int depend_action_6 => _depend_action_6;
			[global::OpenPCR.ImplicitMigration("4cd50481-d800-432b-885e-b4c049d9318f")]
			public int depend_action_7 => _depend_action_7;
			[global::OpenPCR.ImplicitMigration("1c9862b2-aba2-4013-aa57-59a36608f708")]
			public int depend_action_8 => _depend_action_8;
			[global::OpenPCR.ImplicitMigration("17acd96e-461f-4b3c-8d28-a0e22f918500")]
			public int depend_action_9 => _depend_action_9;
			[global::OpenPCR.ImplicitMigration("84150ba3-9836-4597-8b7e-f8d4a88c9a15")]
			public int depend_action_10 => _depend_action_10;
			[global::OpenPCR.ImplicitMigration("7e607827-570e-4681-b78e-cf0cfff96c95")]
			public int depend_action_11 => _depend_action_11;
			[global::OpenPCR.ImplicitMigration("cc9866ca-98fc-4fc6-9734-f89a1e30ab02")]
			public int depend_action_12 => _depend_action_12;
			[global::OpenPCR.ImplicitMigration("175d8818-63ec-4972-a6a5-4b44d9db076b")]
			public int depend_action_13 => _depend_action_13;
			[global::OpenPCR.ImplicitMigration("7ec46d84-2f6e-434a-b604-c2fbc00c371f")]
			public int depend_action_14 => _depend_action_14;
			[global::OpenPCR.ImplicitMigration("34c0a6d4-e13a-4622-ad8d-16d9aba9f273")]
			public int depend_action_15 => _depend_action_15;
			[global::OpenPCR.ImplicitMigration("e8e8921b-0959-4e4d-b30f-edc79c41bba3")]
			public int depend_action_16 => _depend_action_16;
			[global::OpenPCR.ImplicitMigration("6d4ecc2c-1a85-45ce-b6f7-47daabb98f77")]
			public int depend_action_17 => _depend_action_17;
			[global::OpenPCR.ImplicitMigration("76336f6b-ba0b-4815-afa4-fa4f9c333ba5")]
			public int depend_action_18 => _depend_action_18;
			[global::OpenPCR.ImplicitMigration("ac49acf1-b4e7-4665-bc3c-a30dd476783c")]
			public int depend_action_19 => _depend_action_19;
			[global::OpenPCR.ImplicitMigration("29586f38-49b3-4f85-bc61-7526a1ef3573")]
			public int depend_action_20 => _depend_action_20;

			protected global::System.Int32 _skill_id;
			protected global::System.String _name;
			protected global::System.Int32 _skill_type;
			protected global::System.Int32 _skill_area_width;
			protected global::System.Double _skill_cast_time;
			protected global::System.Double _boss_ub_cool_time;
			protected global::System.Int32 _action_1;
			protected global::System.Int32 _action_2;
			protected global::System.Int32 _action_3;
			protected global::System.Int32 _action_4;
			protected global::System.Int32 _action_5;
			protected global::System.Int32 _action_6;
			protected global::System.Int32 _action_7;
			protected global::System.Int32 _action_8;
			protected global::System.Int32 _action_9;
			protected global::System.Int32 _action_10;
			protected global::System.Int32 _action_11;
			protected global::System.Int32 _action_12;
			protected global::System.Int32 _action_13;
			protected global::System.Int32 _action_14;
			protected global::System.Int32 _action_15;
			protected global::System.Int32 _action_16;
			protected global::System.Int32 _action_17;
			protected global::System.Int32 _action_18;
			protected global::System.Int32 _action_19;
			protected global::System.Int32 _action_20;
			protected global::System.Int32 _depend_action_1;
			protected global::System.Int32 _depend_action_2;
			protected global::System.Int32 _depend_action_3;
			protected global::System.Int32 _depend_action_4;
			protected global::System.Int32 _depend_action_5;
			protected global::System.Int32 _depend_action_6;
			protected global::System.Int32 _depend_action_7;
			protected global::System.Int32 _depend_action_8;
			protected global::System.Int32 _depend_action_9;
			protected global::System.Int32 _depend_action_10;
			protected global::System.Int32 _depend_action_11;
			protected global::System.Int32 _depend_action_12;
			protected global::System.Int32 _depend_action_13;
			protected global::System.Int32 _depend_action_14;
			protected global::System.Int32 _depend_action_15;
			protected global::System.Int32 _depend_action_16;
			protected global::System.Int32 _depend_action_17;
			protected global::System.Int32 _depend_action_18;
			protected global::System.Int32 _depend_action_19;
			protected global::System.Int32 _depend_action_20;
			protected global::System.String _description;
			protected global::System.Int32 _icon_type;

			[global::OpenPCR.Migration("9b3ca794-fea9-4059-85ac-25796ed0c9eb")]
			public void SetUp()
			{
				ActionIds = new List<int>();
				ActionIds.Add(action_1);
				ActionIds.Add(action_2);
				ActionIds.Add(action_3);
				ActionIds.Add(action_4);
				ActionIds.Add(action_5);
				ActionIds.Add(action_6);
				ActionIds.Add(action_7);
				ActionIds.Add(action_8);
				ActionIds.Add(action_9);
				ActionIds.Add(action_10);
				ActionIds.Add(action_11);
				ActionIds.Add(action_12);
				ActionIds.Add(action_13);
				ActionIds.Add(action_14);
				ActionIds.Add(action_15);
				ActionIds.Add(action_16);
				ActionIds.Add(action_17);
				ActionIds.Add(action_18);
				ActionIds.Add(action_19);
				ActionIds.Add(action_20);
				DependedIds = new List<int>();
				DependedIds.Add(depend_action_1);
				DependedIds.Add(depend_action_2);
				DependedIds.Add(depend_action_3);
				DependedIds.Add(depend_action_4);
				DependedIds.Add(depend_action_5);
				DependedIds.Add(depend_action_6);
				DependedIds.Add(depend_action_7);
				DependedIds.Add(depend_action_8);
				DependedIds.Add(depend_action_9);
				DependedIds.Add(depend_action_10);
				DependedIds.Add(depend_action_11);
				DependedIds.Add(depend_action_12);
				DependedIds.Add(depend_action_13);
				DependedIds.Add(depend_action_14);
				DependedIds.Add(depend_action_15);
				DependedIds.Add(depend_action_16);
				DependedIds.Add(depend_action_17);
				DependedIds.Add(depend_action_18);
				DependedIds.Add(depend_action_19);
				DependedIds.Add(depend_action_20);
				ActionDataList = new List<MasterSkillAction.SkillAction>();
				for (int i = 0, count = ActionIds.Count; i < count; i++)
				{
					int actionId = ActionIds[i];
					if (actionId != 0)
					{
						var action = masterDataMng.masterSkillAction[actionId];
						if (action != null)
						{
							action.DependActionId = DependedIds[i];
							ActionDataList.Add(action);
							var labyrinth = masterDataMng.masterLabyrinthSkillActionReplace.Get(actionId);
							if (labyrinth != null)
								labyrinth.DependActionId = DependedIds[i];
						}
					}
				}
			}

			[global::OpenPCR.Migration("afd1d4c5-748c-439a-8a98-298b237e2253")]
			public SkillData(
				int skill_id = 0, bool nameIsNull = true, string name = "", int skill_type = 0, int skill_area_width = 0,
				double skill_cast_time = 0.0, double boss_ub_cool_time = 0.0, int action_1 = 0, int action_2 = 0, int action_3 = 0,
				int action_4 = 0, int action_5 = 0, int action_6 = 0, int action_7 = 0, int action_8 = 0, int action_9 = 0,
				int action_10 = 0, int action_11 = 0, int action_12 = 0, int action_13 = 0, int action_14 = 0, int action_15 = 0,
				int action_16 = 0, int action_17 = 0, int action_18 = 0, int action_19 = 0, int action_20 = 0,
				int depend_action_1 = 0, int depend_action_2 = 0, int depend_action_3 = 0, int depend_action_4 = 0,
				int depend_action_5 = 0, int depend_action_6 = 0, int depend_action_7 = 0, int depend_action_8 = 0,
				int depend_action_9 = 0, int depend_action_10 = 0, int depend_action_11 = 0, int depend_action_12 = 0,
				int depend_action_13 = 0, int depend_action_14 = 0, int depend_action_15 = 0, int depend_action_16 = 0,
				int depend_action_17 = 0, int depend_action_18 = 0, int depend_action_19 = 0, int depend_action_20 = 0,
				string description = "", int icon_type = 0)
			{
				_skill_id = skill_id;
				this.nameIsNull = nameIsNull;
				_name = name;
				_skill_type = skill_type;
				_skill_area_width = skill_area_width;
				_skill_cast_time = skill_cast_time;
				_boss_ub_cool_time = boss_ub_cool_time;
				_action_1 = action_1;
				_action_2 = action_2;
				_action_3 = action_3;
				_action_4 = action_4;
				_action_5 = action_5;
				_action_6 = action_6;
				_action_7 = action_7;
				_action_8 = action_8;
				_action_9 = action_9;
				_action_10 = action_10;
				_action_11 = action_11;
				_action_12 = action_12;
				_action_13 = action_13;
				_action_14 = action_14;
				_action_15 = action_15;
				_action_16 = action_16;
				_action_17 = action_17;
				_action_18 = action_18;
				_action_19 = action_19;
				_action_20 = action_20;
				_depend_action_1 = depend_action_1;
				_depend_action_2 = depend_action_2;
				_depend_action_3 = depend_action_3;
				_depend_action_4 = depend_action_4;
				_depend_action_5 = depend_action_5;
				_depend_action_6 = depend_action_6;
				_depend_action_7 = depend_action_7;
				_depend_action_8 = depend_action_8;
				_depend_action_9 = depend_action_9;
				_depend_action_10 = depend_action_10;
				_depend_action_11 = depend_action_11;
				_depend_action_12 = depend_action_12;
				_depend_action_13 = depend_action_13;
				_depend_action_14 = depend_action_14;
				_depend_action_15 = depend_action_15;
				_depend_action_16 = depend_action_16;
				_depend_action_17 = depend_action_17;
				_depend_action_18 = depend_action_18;
				_depend_action_19 = depend_action_19;
				_depend_action_20 = depend_action_20;
				_description = description;
				_icon_type = icon_type;
				SetUp();
			}
		}

		private MasterSkillDatabase _db;
		private Dictionary<int, SkillData> _lazyPrimaryKeyDictionary;

		[global::OpenPCR.Migration("1a824d3e-f511-423e-9b29-5991987af7ff")]
		public MasterSkillData(MasterSkillDatabase db) : base(db)
		{
			_lazyPrimaryKeyDictionary = new Dictionary<int, SkillData>();
			_db = db;
		}

		[global::OpenPCR.Migration("51c82929-8394-4496-bf83-495cb4cab892")]
		public override void Unload()
		{
			_lazyPrimaryKeyDictionary = null;
		}
	}
}
