using global::OpenPCR.Foundation;
using global::OpenPCR.Runtime.Api;
using System;
using System.Linq;
using System.Collections.Generic;
using Common;

namespace Elements
{
	public partial class SaveDataManager : ManagerSingleton<SaveDataManager>
	{
		public bool AdvantageAndBreakdownBonusShows
		{
			[global::OpenPCR.Migration("97a5284e-adbd-46ff-9c48-788af629c222")]
			get => global::OpenPCR.PreparedSettingsInputs.Read<bool>(this, "AdvantageAndBreakdownBonusShows");
			[global::OpenPCR.Migration("1fdf8754-c47b-4a44-9314-2bba6962e17c")]
			set => global::OpenPCR.PreparedSettingsInputs.Write(this, nameof(AdvantageAndBreakdownBonusShows), value);
		}

		public int MainQuestAutoProgressUbSettingIndex
		{
			[global::OpenPCR.Migration("31f18446-4c15-4f05-ba6c-9f9402d13437")]
			get => getInt(eSaveKey.MAIN_QUEST_AUTO_PROGRESS_UB_SETTING_INDEX, 0, false);
			[global::OpenPCR.Migration("c2e69a3a-4cc3-41cb-969f-21b38c73af74")]
			set => setInt(eSaveKey.MAIN_QUEST_AUTO_PROGRESS_UB_SETTING_INDEX, value, false);
		}

		public int EventQuestAutoProgressUbSettingIndex
		{
			[global::OpenPCR.Migration("17af6684-e44c-46b5-a818-7f519fa3ad6e")]
			get => getInt(eSaveKey.EVENT_QUEST_AUTO_PROGRESS_UB_SETTING_INDEX, 0, false);
			[global::OpenPCR.Migration("b503d5f5-793f-4f13-8018-87becabd4901")]
			set => setInt(eSaveKey.EVENT_QUEST_AUTO_PROGRESS_UB_SETTING_INDEX, value, false);
		}

		public bool UseUbSetMode
		{
			[global::OpenPCR.Migration("70ef2a07-fc1b-4061-99d9-d1038d39224b")]
			get
			{ return global::OpenPCR.PreparedSettingsInputs.Read<bool>(this, nameof(UseUbSetMode)); }

			[global::OpenPCR.Migration("92231dce-191a-4865-9869-a6a40c834d29")]
			set
			{
				global::OpenPCR.PreparedSettingsInputs.Write(this, nameof(UseUbSetMode), value);
			}
		}

		public int BattlePlayUbEffect
		{
			[global::OpenPCR.Migration("468641de-179d-4359-ab8c-9329b1a74dcb")]
			get => global::OpenPCR.PreparedSettingsInputs.Read<int>(this, nameof(BattlePlayUbEffect));
			[global::OpenPCR.Migration("52201be8-17e9-40ba-88a1-185d6a79d17d")]
			set => global::OpenPCR.PreparedSettingsInputs.Write(this, nameof(BattlePlayUbEffect), value);
		}

		public int BattlePlayUbEffectClanBattle
		{
			[global::OpenPCR.Migration("11957c60-4a8b-4b4f-85b6-d14f86040d05")]
			get => global::OpenPCR.PreparedSettingsInputs.Read<int>(this, nameof(BattlePlayUbEffectClanBattle));
			[global::OpenPCR.Migration("84edf52f-7cd0-41a0-9a5a-3f171b618e59")]
			set => global::OpenPCR.PreparedSettingsInputs.Write(this, nameof(BattlePlayUbEffectClanBattle), value);
		}

		public bool IsPrincessUpMovieSpeedUp
		{
			[global::OpenPCR.Migration("26561385-e45b-4846-b040-5bfbfe4baad4")]
			get
			{
				return getBool(eSaveKey.BATTLE_PRINCESS_UB_MOVIE_SPEED_UP, false);
			}

			[global::OpenPCR.Migration("43ccebd5-50be-4970-a049-3673c15e4361")]
			set
			{
				setBool(eSaveKey.BATTLE_PRINCESS_UB_MOVIE_SPEED_UP, value);
			}
		}

		public enum eBattleMaxSpeed
		{
			TWICE = 2,
			QUADRUPLE = 4
		}

		public enum eVoiceAssetDownload
		{
			OFF = 0,
			ON = 1
		}

		public enum eMoviQuality
		{
			Low = 0,
			High = 1
		}

		private eVoiceAssetDownload voiceAssetDownloadValue = eVoiceAssetDownload.ON;
		private eMoviQuality movieQualityDownloadValue = eMoviQuality.High;
		private SavedataManager cuteSaveDataManager;
		private CutInData cutInData;
		private int battleFrameRate = 30;
		public int TalentFormationBonusConfirm
		{
			[global::OpenPCR.Migration("b0de600d-b0cc-43c0-915b-845d3e26511d")]
			get
			{
				return global::OpenPCR.PreparedSettingsInputs.Read<int>(this, "TalentFormationBonusConfirm");
			}

			[global::OpenPCR.Migration("541f45e9-1c10-4ec3-b6ff-1bcce6e89d0e")]
			set
			{
				global::OpenPCR.PreparedSettingsInputs.Write(this, nameof(TalentFormationBonusConfirm), value);
			}
		}

		public bool TalentFormationBonusFirst
		{
			[global::OpenPCR.Migration("0a668678-fe58-47ae-bfee-92ae58581be9")]
			get
			{
				return global::OpenPCR.PreparedSettingsInputs.Read<bool>(this, "TalentFormationBonusFirst");
			}

			[global::OpenPCR.Migration("a2265f76-0f47-4540-a1fe-c009b193ba37")]
			set
			{
				global::OpenPCR.PreparedSettingsInputs.Write(this, nameof(TalentFormationBonusFirst), value);
			}
		}

		[global::OpenPCR.Migration("06327d79-74ca-46cb-bc61-53af3a5f7ae1")]
		private bool getBool(eSaveKey _searchKey, bool _defaultValue = false)
		{
			if (cuteSaveDataManager == null)
				throw new global::OpenPCR.OutOfBoundaryException("Device save data is unavailable in a prepared battle.");
			return cuteSaveDataManager.GetBool(_searchKey, _defaultValue, false);
		}

		[global::OpenPCR.Migration("02fa6045-cd05-4e83-a2c6-43161ef71796")]
		private void setBool(eSaveKey _setKey, bool _setValue)
		{
			if (cuteSaveDataManager == null)
				throw new global::OpenPCR.OutOfBoundaryException("Device save data is unavailable in a prepared battle.");
			cuteSaveDataManager.SetBool(_setKey, _setValue, false);
		}

		[global::OpenPCR.Migration("559f7093-e4f3-4c35-8eea-e43a48dbba08")]
		private int getInt(eSaveKey _searchKey, int _defaultValue = 0, bool withOutViewID = false)
		{
			if (cuteSaveDataManager == null)
				throw new global::OpenPCR.OutOfBoundaryException("Device save data is unavailable in a prepared battle.");
			int result = cuteSaveDataManager.GetInt(_searchKey, _defaultValue, withOutViewID);
			if (_searchKey == eSaveKey.MOVIE_HIGH_QUALITY_ASSET_DOWNLOAD)
			{
				int newer = cuteSaveDataManager.GetIntForStringKey("NewMovieSetting", -1, true);
				if (newer < 0)
					cuteSaveDataManager.SetIntForStringKey("NewMovieSetting", result, true);
				else
				{
					cuteSaveDataManager.SetIntForStringKey("NewMovieQuality", newer != 0 ? 2 : 1, true);
					return newer;
				}
			}

			return result;
		}

		[global::OpenPCR.Migration("0ce1b4d7-cac2-4b98-b361-b9d76c54d605")]
		private void setInt(eSaveKey _setKey, int _setValue, bool withOutViewID = false)
		{
			if (cuteSaveDataManager == null)
				throw new global::OpenPCR.OutOfBoundaryException("Device save data is unavailable in a prepared battle.");
			if (_setKey == eSaveKey.MOVIE_HIGH_QUALITY_ASSET_DOWNLOAD)
				cuteSaveDataManager.SetIntForStringKey("NewMovieSetting", _setValue, true);
			else
				cuteSaveDataManager.SetInt(_setKey, _setValue, withOutViewID);
		}

		public bool IsBattleSpeedQuadruple
		{
			[global::OpenPCR.Migration("2bae21f6-59f6-422e-98aa-d5e8b86ec8b0")]
			get
			{
				return global::OpenPCR.PreparedSettingsInputs.ReadBool(this, "IsBattleSpeedQuadruple");
			}

			[global::OpenPCR.Migration("b4408cda-dc31-4836-a8a7-5c66b1f07ded")]
			set
			{
				global::OpenPCR.PreparedSettingsInputs.Write(this, nameof(IsBattleSpeedQuadruple), value);
			}
		}

		public bool ApplySkinSettingsFromOtherUsers
		{
			[global::OpenPCR.Migration("f93b6462-c9c8-4cc4-a5bb-da9d05f72c67")]
			get
			{
				return global::OpenPCR.PreparedSettingsInputs.ReadBool(this, "ApplySkinSettingsFromOtherUsers");
			}

			[global::OpenPCR.Migration("7538e97f-e134-4634-a0c6-f22184f99628")]
			set
			{
				global::OpenPCR.PreparedSettingsInputs.Write(this, nameof(ApplySkinSettingsFromOtherUsers), value);
			}
		}

		public int MultiTargetConfirm
		{
			[global::OpenPCR.Migration("288afd1d-9a3d-405f-a8ae-e4eef8633564")]
			get
			{
				return global::OpenPCR.PreparedSettingsInputs.Read<int>(this, "MultiTargetConfirm");
			}

			[global::OpenPCR.Migration("b263a638-1ea7-4b76-871c-d051c9537b88")]
			set
			{
				global::OpenPCR.PreparedSettingsInputs.Write(this, nameof(MultiTargetConfirm), value);
			}
		}

		public bool MultiTargetFirst
		{
			[global::OpenPCR.Migration("d071371b-823b-4132-afab-fdd0d5ac0780")]
			get
			{
				return global::OpenPCR.PreparedSettingsInputs.Read<bool>(this, "MultiTargetFirst");
			}

			[global::OpenPCR.Migration("8cf6f5d7-7ea9-4e27-9673-d3fb30d6c1eb")]
			set
			{
				global::OpenPCR.PreparedSettingsInputs.Write(this, nameof(MultiTargetFirst), value);
			}
		}

		public bool ResetSkillReserveEveryTime
		{
			[global::OpenPCR.Migration("cd2bd34b-0d2a-48be-a2db-982d942675bc")]
			get
			{
				return global::OpenPCR.PreparedSettingsInputs.Read<bool>(this, nameof(ResetSkillReserveEveryTime));
			}

			[global::OpenPCR.Migration("98213faf-8c6f-47f4-acfd-49aaef7fd279")]
			set
			{
				global::OpenPCR.PreparedSettingsInputs.Write(this, nameof(ResetSkillReserveEveryTime), value);
			}
		}

		public ePlaybackType CutInPlaybackType
		{
			[global::OpenPCR.Migration("9babffa1-f374-4e72-99da-9fc850e6f123")]
			get
			{
				return cutInData.PlaybackType;
			}

			[global::OpenPCR.Migration("a42c913f-2c6f-44f4-bb89-e25e009ed69b")]
			set
			{
				cutInData.PlaybackType = value;
			}
		}

		public AutoSpeedSetting AutoSpeedSetting
		{
			[global::OpenPCR.Migration("7117442a-8940-4aaf-a089-df7d40056dbd")]
			get
			{
				// Each read deserializes a fresh object from the supplied local setting.
				AutoSpeedSetting stored = global::OpenPCR.PreparedSettingsInputs.Read<AutoSpeedSetting>(this, "AutoSpeedSetting");
				return new AutoSpeedSetting { ButtonState = stored.ButtonState, IsSpeedUp = stored.IsSpeedUp, IsAuto = stored.IsAuto, IsAllSet = stored.IsAllSet };
			}

			[global::OpenPCR.Migration("c0470c91-1b13-45f2-9c87-bad506c2b1fa")]
			set
			{
				global::OpenPCR.PreparedSettingsInputs.Write(this, "AutoSpeedSetting", new AutoSpeedSetting
				{ ButtonState = value.ButtonState, IsSpeedUp = value.IsSpeedUp, IsAuto = value.IsAuto, IsAllSet = value.IsAllSet });
			}
		}

		public int BattleFrameRate
		{
			[global::OpenPCR.Migration("2b8a2af1-649f-4dcd-8894-bf297f9b81f3")]
			get
			{ return battleFrameRate; }

			[global::OpenPCR.Migration("6c759f71-2bf8-42bc-8a35-0268d4c7977d")]
			set
			{
				global::OpenPCR.PreparedSettingsInputs.Write(this, nameof(BattleFrameRate), value);
				battleFrameRate = value;
			}
		}

		public eBattleMaxSpeed ClanReharsalBattleMaxSpeed
		{
			[global::OpenPCR.Migration("99eeb741-1bad-456d-a6fe-5000f0480efb")]
			get
			{
				return (eBattleMaxSpeed)global::OpenPCR.PreparedSettingsInputs.Read<int>(this, "ClanReharsalBattleMaxSpeed");
			}

			[global::OpenPCR.Migration("9722b446-d8d4-48fa-b68c-889298e3c026")]
			set
			{
				global::OpenPCR.PreparedSettingsInputs.Write(this, nameof(ClanReharsalBattleMaxSpeed), (int)value);
			}
		}

		public eBattleMaxSpeed TowerBattleMaxSpeed
		{
			[global::OpenPCR.Migration("c34057a6-5810-4b48-a316-41643ff5e3ef")]
			get
			{
				return (eBattleMaxSpeed)getInt(eSaveKey.TOWER_BATTLE_MAX_SPEED, 4, false);
			}

			[global::OpenPCR.Migration("ed28cc00-d59b-4dc8-83ea-60480c5edad4")]
			set
			{
				setInt(eSaveKey.TOWER_BATTLE_MAX_SPEED, (int)value, false);
			}
		}

		public eBattleMaxSpeed DimensionFaultBattleMaxSpeed
		{
			[global::OpenPCR.Migration("0c6dbea8-8027-46fb-9aec-b38c711d1cf0")]
			get
			{
				return (eBattleMaxSpeed)getInt(eSaveKey.DIMENSION_FAULT_BATTLE_MAX_SPEED, 4, false);
			}

			[global::OpenPCR.Migration("f250be77-9dce-4068-a158-7e1e2ad211ac")]
			set
			{
				setInt(eSaveKey.DIMENSION_FAULT_BATTLE_MAX_SPEED, (int)value, false);
			}
		}



		[global::OpenPCR.Migration("523d2739-e3b3-459b-b3d8-b71611750c40")]
		public void AddCutInPlayedUnitId(int _unitId)
		{
			int charaId = UnitUtility.GetCharaId(_unitId);
			cutInData.AddCharaIdPlayedCutIn(charaId);
		}

		[global::OpenPCR.Migration("c4f97247-7729-4093-bec7-c1067399a93d")]
		private void setString(eSaveKey _setKey, string _setValue, bool withOutViewID = false)
		{
			if (cuteSaveDataManager == null)
				throw new global::OpenPCR.OutOfBoundaryException("Device save data is unavailable in a prepared battle.");
			cuteSaveDataManager.SetString(_setKey, _setValue, withOutViewID);
		}

		[global::OpenPCR.Migration("8209f68e-8645-4e52-9740-5a2684a43965")]
		private string getString(eSaveKey _searchKey, string _defaultValue = "", bool withOutViewID = false)
		{
			if (cuteSaveDataManager == null)
				throw new global::OpenPCR.OutOfBoundaryException("Device save data is unavailable in a prepared battle.");
			return cuteSaveDataManager.GetString(_searchKey, _defaultValue, withOutViewID);
		}

		[global::OpenPCR.Migration("76e7cfba-3451-4b80-947b-a9588a055c17")]
		public void Save()
		{
			global::OpenPCR.PreparedSettingsInputs.Save(this);
		}

		[global::OpenPCR.Migration("e9307746-2729-4854-888f-6583a699cd93")]
		public bool IsCutInPlayedChara(int unitId)
		{
			return cutInData.IsCutInPlayedChara(unitId);
		}

		[global::OpenPCR.Migration("52d59d3c-ed89-4d61-9159-3d758173c5bf")]
		protected override void onInit()
		{
			throw new OpenPCR.OutOfBoundaryException("Elements.SaveDataManager::onInit persistence environment initialization and legacy tips migration");
		}
		public List<int> TrialBattleInfinityHpActiveQuestIds
		{
			[global::OpenPCR.Migration("0b3daf7c-be01-45a4-893a-990dce0fae06")]
			get => new List<int>(global::OpenPCR.PreparedSettingsInputs.Read<List<int>>(this, nameof(TrialBattleInfinityHpActiveQuestIds)));
			[global::OpenPCR.Migration("76cd5804-6fc0-4c93-9711-d93aac809c68")]
			set => global::OpenPCR.PreparedSettingsInputs.Write(this, nameof(TrialBattleInfinityHpActiveQuestIds), new List<int>(value));
		}
		[global::OpenPCR.Migration("9b90612c-9631-4c9d-b34f-19ca94771770")]
		private void setIntList(eSaveKey _setKey, List<int> _setValue)
		{
			if (cuteSaveDataManager == null)
				throw new global::OpenPCR.OutOfBoundaryException("Device save data is unavailable in a prepared battle.");
			if (_setValue == null)
				throw new NullReferenceException();
			global::OpenPCR.Foundation.SavedataManager manager = cuteSaveDataManager;
			int[] values = _setValue.ToArray();
			manager.SetIntArray(_setKey, values);
		}
	}
}
