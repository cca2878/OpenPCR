using System.Collections.Generic;
using global::OpenPCR.DbStubs;

namespace Elements.Data
{
	public class MasterHatsuneSpecialBattle : AbstractMasterData
	{
		public class HatsuneSpecialBattle
		{
			protected global::System.Int32 _event_id;
			protected global::System.Int32 _mode;
			protected global::System.Int32 _recommended_level;
			protected global::System.Int32 _purpose_type;
			protected global::System.Int32 _purpose_count;
			protected global::System.Int32 _trigger_hp;
			protected global::System.Int32 _story_id_mode_start;
			protected global::System.Int32 _story_id_mode_end;
			protected global::System.Int32 _wave_group_id;
			protected global::System.Int32 _unnecessary_defeat_chara;
			protected global::System.Double _story_start_second;
			protected global::System.Double _action_start_second;
			protected global::System.Int32 _hp_gauge_color_flag;
			protected global::System.Int32 _start_idle_trigger;
			protected global::System.Double _appear_time;
			protected global::System.Double _detail_boss_bg_size;
			protected global::System.Double _detail_boss_bg_height;
			protected global::System.String _detail_boss_motion;
			protected global::System.Boolean _is_hide_boss;
			[global::OpenPCR.ImplicitMigration("2a0a11d2-5601-4e7a-855f-794d11f38356")]
			public global::System.Int32 purpose_count => _purpose_count;
			[global::OpenPCR.ImplicitMigration("51aa8811-c876-4b54-8d54-70ce0d163d3d")]
			public global::System.Double action_start_second => _action_start_second;
			[global::OpenPCR.ImplicitMigration("149ab208-466c-47b7-8ca3-7fabc1139cfb")]
			public global::System.Double appear_time => _appear_time;
			[global::OpenPCR.ImplicitMigration("5efb8e0f-c0cd-4477-bfb8-97a12e6e8e57")]
			public global::System.Int32 start_idle_trigger => _start_idle_trigger;

			[global::OpenPCR.Migration("b61da560-6610-49db-adeb-30931798c4e3")]
			public HatsuneSpecialBattle(int event_id = 0, int mode = 0, int recommended_level = 0, int purpose_type = 0, int purpose_count = 0, int trigger_hp = 0, int story_id_mode_start = 0, int story_id_mode_end = 0, int wave_group_id = 0, int unnecessary_defeat_chara = 0, double story_start_second = 0.0, double action_start_second = 0.0, int hp_gauge_color_flag = 0, int start_idle_trigger = 0, double appear_time = 0.0, double detail_boss_bg_size = 0.0, double detail_boss_bg_height = 0.0, string detail_boss_motion = "", bool is_hide_boss = false)
			{
				_event_id = event_id;
				_mode = mode;
				_recommended_level = recommended_level;
				_purpose_type = purpose_type;
				_purpose_count = purpose_count;
				_trigger_hp = trigger_hp;
				_story_id_mode_start = story_id_mode_start;
				_story_id_mode_end = story_id_mode_end;
				_wave_group_id = wave_group_id;
				_unnecessary_defeat_chara = unnecessary_defeat_chara;
				_story_start_second = story_start_second;
				_action_start_second = action_start_second;
				_hp_gauge_color_flag = hp_gauge_color_flag;
				_start_idle_trigger = start_idle_trigger;
				_appear_time = appear_time;
				_detail_boss_bg_size = detail_boss_bg_size;
				_detail_boss_bg_height = detail_boss_bg_height;
				_detail_boss_motion = detail_boss_motion;
				_is_hide_boss = is_hide_boss;
			}
		}

		private MasterHatsuneDatabase _db;
		private Dictionary<ulong, HatsuneSpecialBattle> _lazyPrimaryKeyDictionary;
		private Dictionary<int, List<HatsuneSpecialBattle>> _dictionaryOfListWithEventId;
		private Dictionary<int, List<HatsuneSpecialBattle>> _dictionaryOfListWithWaveGroupId;
		[global::OpenPCR.Migration("527e6f11-8a2e-43f9-8dd0-f17d149f08f2")]
		public MasterHatsuneSpecialBattle(MasterHatsuneDatabase db) : base(db)
		{
			_lazyPrimaryKeyDictionary = new Dictionary<ulong, HatsuneSpecialBattle>();
			_dictionaryOfListWithEventId = new Dictionary<int, List<HatsuneSpecialBattle>>();
			_dictionaryOfListWithWaveGroupId = new Dictionary<int, List<HatsuneSpecialBattle>>();
			_db = db;
		}

		[global::OpenPCR.Migration("25dd6850-cf91-40ac-8ced-456fa58514d4")]
		public override void Unload()
		{
			_lazyPrimaryKeyDictionary = null;
			_dictionaryOfListWithEventId = null;
			_dictionaryOfListWithWaveGroupId = null;
		}
	}
}
