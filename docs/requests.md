# 战斗请求

请求有两个版本，读取入口按根对象的 `Schema` 区分：

| 版本 | 形状 | 状态 |
| --- | --- | --- |
| `openpcr-battle/v3` | C# 请求类型的序列化：字段名是成员名，`Scenario.Mode` 选择玩法 | 当前格式 |
| `openpcr-battle/v2` | 一份通用文档，账号和玩法段沿用服务器字段名 | 继续可读；`OpenPCR.Runner upgrade <file>` 转为 v3 |

一份请求描述一个战斗序列：公会战、训练场、普通竞技场和黎明界普通／困难关卡是一场；公主竞技场和黎明界 EX 按队依次运行。结果的版本与请求相同，见 [战斗结果](results.md)。

PvE 敌人由玩法的场景 ID 从 masterdata 推导；PvP 对手由调用方提供。除公会战可设置不超过当期标准时限的时限（补偿刀／模拟战）外，请求不能覆盖玩法时限和背景。只用于结算关联的值（`battle_log_id`、`viewer_id`、`enter_id` 等）不是输入。

## v3

```jsonc
{
  "Schema": "openpcr-battle/v3",
  "MasterVersion": "202612311512",   // 资源版本号，对应 <resources>/masterdata_<版本>.db 与 prefab_<版本>.db
  "Scenario": {
    "Mode": "ClanTrial",             // ClanBattle、ClanTrial、Arena、GrandArena、Labyrinth
    "Player": { },                   // BattlePlayer：账号范围的输入
    "Settings": { },                 // BattleDeviceSettings：设备本地设置
    "ClanBattleId": 1092, "Phase": 1, "OrderNum": 2,
    "Battle": { "Party": { "Slots": [ { }, null, null, null, null ] }, "Opening": { "Auto": false, "Speed": 1, "SetUnits": [] }, "Seed": 12345 }
  }
}
```

v3 文档只能连同资源读取：`BattleDocument.Read(path, resources)`、`BattleDocument.Parse(json, resources)`，Runner 的各命令用 `--resources`。读取时先按 `MasterVersion` 打开部署的 masterdata，展开文档中的 [声明](#声明)，得到的请求只含具体值；写出（`ToJson`）也只写具体值。

`Scenario` 是 C# 的 `BattleScenario`，各玩法的字段就是对应类型的成员：

| Mode | C# 类型 | 玩法字段 |
| --- | --- | --- |
| `ClanBattle` | `ClanBattleRequest` | `ClanBattleId`、`Phase`、`OrderNum`；`Battle`：`Party`、`Opening`、`Seed`、可选 `Operations`；可选 `LapNum`、`BossHp`、`LimitTime`、`QuadSpeed`、`Map`（本期会战地图，省略时取部署的 masterdata） |
| `ClanTrial` | `ClanTrialRequest` | 训练场的会战模式：`ClanBattleId`、`Phase`、`OrderNum`、`Battle`；可选 `InfinityHp`、`Map`。只有训练场可以带支援 |
| `Arena` | `ArenaRequest` | `OpponentTeamLevel`；`Battles`：1 个 `{Attackers, Defenders, Seed, Speed}`；可选 `OpponentEnhancements` |
| `GrandArena` | `GrandArenaRequest` | 同 `Arena`，`Battles` 为 2～3 个 |
| `Labyrinth` | `LabyrinthRequest` | `Labyrinth`：`QuestId`、`Difficulty`、`AlphaRupee`、`Roster`、`Relics`、`EnhanceNodes`、可选 `OtherOwned`、`StartState`；`Battles`：1～3 个 `{Party, Opening, Seed}`，`Party` 是 `Roster` 中的角色 ID |

- 任意对象出现未知字段、重复键或缺少必需字段时请求被拒绝。没有默认值的成员必须写出，可空的写 `null`；有默认值的成员可以省略。
- 枚举写名字，例如 `"Npc"`、`"MANUAL"`。
- 竞技场的每局没有开场设置：强制 AUTO、无 SET 和战斗中操作，只写 `Seed` 和 `Speed`。
- 各字段的取值范围和玩法规则与 [v2](#v2) 的对应字段相同。

### 角色与队伍

`Party` 是 `BattleParty`：`Slots` 按编队顺序最多 5 格，`null` 是空位。训练场支援写在空格上：`SupportSlot`（从 0 起）与 `Support`（支援角色的轻量数据）一起给出。

角色是 `BattleCharacter`：`Id`、`Level`、`Rarity`、`Rank`、`Skills` 必需；`BattleRarity`、`ExceedStage`、`ResistStatusId`、`ResistVariationId`、`UnlockRarity6`、`Skin`、`Bonus`、`Equipment`、`UniqueEquipment`、`ExEquipment`、`ClanExEquipment` 可省略，省略时为 0、null 或空表。`ExEquipment` 和 `ClanExEquipment` 是 3 个槽或空表。

角色的 `ConnectRank`、`ConnectRankLimit` 只接受 0，装备槽的 `IsSpecialized` 只接受 `false` 或 0。这些字段可以省略。v2 和服务器导入使用 `connect_rank`、`connect_rank_limit`、`is_specialized`。仅[黎明界 NPC](labyrinth.md) 可以在成员上另给初始上限 3，实际等级仍须为 0。

`Skills` 指定技能 ID、等级和槽号。

```jsonc
"Skills": {
  "UnionBurst": [{ "SkillId": 1001001, "SkillLevel": 100, "SlotNumber": 0 }],
  "Main": [{ "SkillId": 1001002, "SkillLevel": 100, "SlotNumber": 0 }, { "SkillId": 1001003, "SkillLevel": 100, "SlotNumber": 1 }],
  "Ex": [{ "SkillId": 1001501, "SkillLevel": 100, "SlotNumber": 0 }],
  "Free": []
}
```

### 声明

声明是输入的简写，读取时按部署的 masterdata 展开成具体值，只用于账号养成：角色出现的位置（两种会战的 `Battle.Party`、竞技场每局的 `Attackers` 和 `Defenders`、黎明界的 `Roster[].Character` 与 `OtherOwned`）都可以写声明，`Player` 的 `TeamLevel` 和 `ReadStoryIds` 可以写 `"Max"`。训练场支援是服务器格式，不能写声明。声明的 JSON 是具体值 JSON 的超集，具体值原样保留。

| 位置 | 声明 |
| --- | --- |
| `Player.TeamLevel` | `"Max"`：`experience_team` 行数减 1（原生 `UserUtil.GetMaxTeamLevel`） |
| `Player.ReadStoryIds` | `"Max"`：`chara_story_status` 中 `chara_id_1`～`chara_id_20` 含本方任一角色的全部剧情，按 ID 升序 |
| 角色 `ExceedStage` | `"Max"`：该角色在 `exceed_level_unit` 中的最高阶段，没有时为 0 |
| 角色 `Level` | `"Max"`：所属一方的队伍等级加该阶段的 `increase_level_limit`（原生 `UnitUtility.GetUnitLimitLevel`）。己方用 `Player.TeamLevel`，竞技场防守方用 `OpponentTeamLevel`，黎明界 NPC 用队伍等级上限 |
| 角色 `Rarity`、`Rank` | `"Max"`：`unit_rarity` 的最高星级、`unit_promotion` 的最高 Rank |
| 角色 `Equipment` | `"Max"`：该 Rank 的 6 个槽，`999999` 是尚未实装的空槽，其余装上并取最高强化等级 |
| 角色 `UniqueEquipment` | `"Max"`：Rank 7 以下没有专武槽（原生 `GetUniqueEquipSlotNum`）；否则每个专武装上，等级和 Rank 都取 Max |
| 角色 `ExEquipment`、`ClanExEquipment` | `"Max"`：3 个部位，各槽的装备和点数都取 Max，无副属性 |
| 角色 `SkillLevels` | 代替 `Skills`，二者只写一个，见下文 |

**逐槽声明。** 列表写具体元素时，元素中的下列成员可以单独写 `"Max"`，元素的位置就是槽位：

| 元素 | 成员 | 取值 |
| --- | --- | --- |
| `Equipment[i]` | `Id` | 该 Rank 在第 i 槽的装备 |
| | `EnhancementLevel` | 装备的 `promotion_level` 在 `equipment_enhance_data` 中的最高等级；`EnhancementPt` 随之取该等级的累计点数。未装备（`IsSlot` 为 false）时为 0 |
| `UniqueEquipment[i]` | `Id` | 该角色专武 i+1 |
| | `EnhancementLevel`、`Rank` | 三者成组取值，`EnhancementPt` 随之取该等级的累计点数：Rank 给定时等级取该 Rank 内最高（原生 `LimitLevel`）；等级给定时 Rank 取该等级所在行；都写 Max 时按原生 `CalcUniqueEquipmentMaxEnhanceLevel`，专武 1 取角色等级满足 `unique_equipment_rankup` 的最高 Rank 及其最高等级，专武 2 取最高等级 |
| `ExEquipment[i]`、`ClanExEquipment[i]` | `ExEquipmentId` | 第 i 个部位（`unit_ex_equipment_slot`）唯一的【行会】金装（`rarity` 3、`clan_battle_equip_flag` 1） |
| | `EnhancementPt` | 该装备星级在 `ex_equipment_enhance_data` 中的点数上限；没有强化数据的星级为 0。需要直接指定装备（`SerialId` 为 0） |

**技能等级。** `SkillLevels` 只给各标准技能槽的等级，技能 ID 按部署的 `unit_skill_data` 推出：

```jsonc
"SkillLevels": { "UnionBurst": 100 }                                   // 各槽都是 100 级
"SkillLevels": { "UnionBurst": "Max" }                                 // 各槽都等于角色等级
"SkillLevels": { "UnionBurst": 100, "Main": [98, "Max"], "Ex": [90] }  // 逐槽，0 表示未学
```

- 省略 `Main`、`Ex` 时各槽都用 `UnionBurst` 的等级；逐槽写时个数必须等于该角色实际有的槽数。`Free` 可写自由技能的具体条目。
- 专武槽装备时，主技能 1、2 用进化版本；按等级查 `unit_skill_data_rf` 换成对应的技能 ID。
- 出战星级为 6 时，UB 用进化版本；出战星级不低于 5 时，EX 技能用进化版本。5 星角色的 `BattleRarity` 非零时按该星级出战，其余情况用 `Rarity`。
- 技能槽按 Rank 开放（`unlock_skill_data`：UB R1、主技能 1 R2、主技能 2 R4、EX R7）。等级来自 `UnionBurst` 默认值或 `"Max"` 的槽在 Rank 未开放时省略，与服务器数据一致；逐槽写出的数值原样保留。

```jsonc
{ "Id": 101101, "Level": "Max", "Rarity": "Max", "Rank": "Max", "ExceedStage": "Max",
  "SkillLevels": { "UnionBurst": "Max" },
  "Equipment": "Max", "UniqueEquipment": "Max", "ExEquipment": "Max", "ClanExEquipment": "Max" }
```

Max 是在其余已给定值约束下的最大值，只读取依赖链上游的值，不反推上游：

```
队伍等级、界限突破 → 角色等级 → 专武 Rank → 专武等级 → 专武点数
                         └──────────────────────→ 技能等级
星级、专武是否装备 → 技能 ID（进化）
Rank → 技能槽是否开放、专武槽是否存在、装备 ID → 装备等级 → 装备点数
EX 部位 → EX 装备 → EX 点数
本方角色 → 剧情
```

- 公会战和训练场的自有角色默认保留原等级。[`Releases.ConnectRankForClanBattle`](#releases) 为 `false` 时以队伍等级为上限。生成 `LimitedUnitData` 时，UB 等级同步到该角色的最终等级，前两个主技能和首个 EX 只在技能已学时同步。
- 无法取值的声明会被拒绝：专武 1 在角色等级达不到首次升阶要求时取 Max、在不存在的槽上写 Max、带库存序号的 EX 槽写 Max、`Skills` 与 `SkillLevels` 都写或都不写。
- `BattleRarity`、`UnlockRarity6`、抗性、皮肤、职能精通、骑士天赋和队伍技能（`Player.Enhancements`）、功能开关都没有声明。6 星角色不读 `UnlockRarity6`。
- 游戏内容的默认值（会战省略 `Map`、`LapNum`、`BossHp`、`LimitTime`，黎明界省略 `StartState`）不是声明，由规划阶段按游戏规则处理。

[`runner resolve`](tools/runner.md#resolve) 输出展开后的请求。C# 中的对应写法是 `CharacterDeclaration` 与 `GrowthResolver`，见 [嵌入使用](embedding.md#声明)。

### 养成校验

`BattleSimulator.Check(request)` 和 [`runner validate`](tools/runner.md#validate) 的 `Findings` 列出游戏不允许的养成：
- 等级超过上限，星级、Rank 和界限突破阶段超过该角色的上限。
- 装备不是该 Rank 在该槽的装备，未实装的槽被装上，强化等级超过上限。
- 专武不属于该槽，Rank 7 以下装备了专武，专武 Rank 超过角色等级允许的上限，等级超过该 Rank 的上限。
- EX 装备与部位不符，会战槽装了非【行会】装备，强化点数超过上限。
- 技能等级超过角色等级，未开放的技能槽有等级。

校验只报告，准备和运行照常接受这些值。服务器生成的竞技场对手可能超出这些限制，例如技能等级高于角色等级。

### 与 v2 的对应

| v2 | v3 |
| --- | --- |
| `Player.user_info.team_level`、`errm` | `Player.TeamLevel`、`EnergyRecoveryRateMax` |
| `Player.ini_setting.log_barrier`、`battle_log_type` | `Player.DamageBarrier`、`LogSwitches` |
| `Player.read_story_ids`、`user_ex_equip` | `Player.ReadStoryIds`、`ExInventory` |
| `Player.princess_knight_info`、`unit_role_list` | `Player.Enhancements`：`PrincessKnight`、`Roles` |
| `Player.unit_list` 与 `Battles[i].Party` 中的 ID | 角色直接写在 `Party.Slots` |
| `ClanBattle.support` 与 `Party` 中的 1 | `Party.SupportSlot` 与 `Party.Support` |
| `ClanBattle.kind` 为 `clan`／`trial` | `Mode` 为 `ClanBattle`／`ClanTrial`；`ClanBattle` 段的字段直接写在场景上 |
| `ClanBattle.boss_hp`、`limit_time`、`lap_num`、`quad_speed`、`infinity_hp` | `BossHp`、`LimitTime`、`LapNum`、`QuadSpeed`、`InfinityHp` |
| `Labyrinth.unit_list` | `Labyrinth.Roster`，每项包含 `Character` 和 `Source`（`Player` 或 `Npc`） |
| NPC 的 `unit_data.connect_rank_limit` | `Labyrinth.Roster[].ConnectRankLimit`，与 `Character` 同级 |
| `Labyrinth.relic_list`、`labyrinth_enhance_node_list`、`start_state` | `Labyrinth.Relics`、`EnhanceNodes`、`StartState` |
| `Arena`／`GrandArena` 的 `opponent_team_level`、`versus_*` 与每局 `Opponent` | `OpponentTeamLevel`、`OpponentEnhancements` 与每局 `Defenders` |

`upgrade` 输出与 v2 请求运行结果相同的 v3 文档；它只接受 v2，重写 v3 用 `resolve`。从游戏服务器的响应生成 `Player`、角色、黎明界上下文和对手，见 [嵌入使用](embedding.md#从服务器响应生成输入) 和 [Runner](tools/runner.md#import)。

完整示例见 [examples/battles](../examples/battles/)，JSON Schema 见 [battle-document.schema.json](schemas/battle-document.schema.json)。

## v2

```jsonc
{
  "Schema": "openpcr-battle/v2",
  "MasterVersion": "202612311512",
  "Player":   { },                   // 己方账号：养成与功能开关
  "Settings": { },                   // 设备本地设置，整份请求共用
  "Battles":  [ { "Party": [100101, 0, 0, 0, 0], "Opening": { "Auto": false, "Speed": 1, "SetUnits": [] }, "Seed": 12345 } ],
  "ClanBattle": { }                  // ClanBattle、Labyrinth、Arena、GrandArena 恰好一个
}
```

`Player` 和各玩法段的游戏字段沿用服务器字段名（snake_case）；服务器形状的对象只读下文列出的字段，其余字段被忽略。根对象、`Settings`、`Battles[i]`、`Opening`、`Releases` 是 OpenPCR 自己的对象（PascalCase），出现未知字段时拒绝。任意层的重复键都被拒绝。公会战（`kind: "clan"`）用 `limit_time` 设置时限。

v2 写法的完整请求见 [tests/data/v2](../tests/data/v2/)，JSON Schema 见 [battle-request.schema.json](schemas/battle-request.schema.json)。

### Player

| 字段 | 必需 | 来源 | 说明 |
| --- | --- | --- | --- |
| `user_info.team_level` | 是 | `load/index` | 玩家等级 |
| `unit_list[]` | 是 | `load/index` | 出战用到的持有角色，字段见下表 |
| `read_story_ids` | 是 | `load/index` | 已读剧情，决定角色剧情加成 |
| `unit_role_list` | 是 | `load/index` | 职能强化，可为空表 |
| `ini_setting.battle_log_type` | 是 | `load/index` | 战斗日志各类型的开关，值为 1 开启。未列出的类型为关闭 |
| `ini_setting.log_barrier` | 是 | `load/index` | `coefficient`、`threshold` |
| `errm` | 是 | `load/index` | TP 回复上限 |
| `Releases` | 是 | 由调用方给出 | 骑士强化、会战等级限制与职能伤害提升开关，见 [Releases](#releases) |
| `princess_knight_info` | 否 | `load/index` | 天赋与队伍技能；省略时没有天赋加成 |
| `user_ex_equip[]` | 有非零 EX 装备序号时 | `load/index` | 按 `serial_id` 查库存。序号为 0 时直接使用槽内的装备数据 |

`unit_list[]` 的角色字段：

| 字段 | 必需 | 说明 |
| --- | --- | --- |
| `id`、`unit_rarity`、`unit_level`、`promotion_level` | 是 | |
| `union_burst`、`main_skill`、`ex_skill`、`free_skill` | 是 | 技能条目 `{skill_id, skill_level, slot_number}`，槽号缺省为 0。公会战和训练场自有角色的 `union_burst` 至少有一项 |
| `equip_slot` | 是 | `{is_slot, id, enhancement_level, enhancement_pt, rank}`；`is_slot` 接受布尔或 0／1 |
| `battle_rarity`、`exceed_stage`、`resist_status_id`、`resist_variation_id` | 否 | 缺省为 0 |
| `unique_equip_slot`、`ex_equip_slot`、`cb_ex_equip_slot` | 否 | 缺省为空 |
| `skin_data`、`unlock_rarity_6_item` | 否 | 缺省为 null |

`unit_param`、`power` 等服务器计算的属性不读取；OpenPCR 从养成字段和 masterdata 重新计算。

### Releases

v2 的 `Player.Releases` 和 v3 的 `Scenario.Player.Releases` 对双方和全部波次生效。

- `KnightEnhance` 为必填布尔值。主线 2-6 已通关（`home/index` 的 `quest_list` 中 11002006 的 `clear_flg > 0`）时填 `true`，影响天赋编成加成和天赋弱点倍率。玩家等级未达到要求时，填 `true` 会被拒绝。
- `ConnectRankForClanBattle` 为可选布尔值，缺省为 `true`，对应国服当前已开放的状态。为 `true` 时，公会战和训练场的自有角色保留原等级，可以高于队伍等级。复现开放前的战斗时填 `false`，以队伍等级为上限。两种情况下都使用会战 EX 槽并同步技能等级。训练场支援始终保留原等级。该开关不影响其它玩法，也不改变账号等级。角色的 `ConnectRank` 和 `ConnectRankLimit` 仍只接受 0。写出请求时总会写明该字段。
- `UnitRoleMixedDamageUp` 为可选布尔值，缺省为 `false`，表示是否把职能伤害提升合并为全伤害提升。当前只支持 `false`，按物理（102）和魔法（103）分别计算，写出请求时省略该字段。填 `true` 时，即使没有职能投入，建场前也会报错。填 `null`、数字或字符串会被拒绝。该开关由调用方显式指定，和 `KnightEnhance` 无关。

[服务器导入](embedding.md#从服务器响应生成输入)不使用缺省值，而是根据 `load/index` 中的开放时间 `crcb` 计算 `ConnectRankForClanBattle`。`crcb` 为正且服务器时间已达到该值时为 `true`，两者的单位都是 Unix 秒。`crcb` 缺失或非正时为 `false`。

v2 和 v3 的输入 Schema 将 `ChangeRarity`、`SkillLevelSync` 和 `SlipDamageLogBarrier` 标为弃用。读取时忽略这三个键的值，写出时省略。`Releases` 中其它未知键仍会被拒绝。旧 `BattleEnvironment` 中的 `SlipDamageLogBarrierReleaseUnixTime` 也会忽略。对数盾仍使用 `DamageBarrier` 的系数和阈值。

### Settings

设备本地设置，没有对应的服务器字段。`PlayMultiTargetAppearance`、`UbSkipMode`、`PlayUbCutIn` 和 `TalentFormationBonusConfirm` 可省略，其余字段必须写出。

| 字段 | 说明 |
| --- | --- |
| `FrameRate` | 设备的战斗帧率设置，30 或 60 |
| `ApplyOtherUserSkins` | 是否采用其他玩家角色（如竞技场对手）的皮肤设置。`false` 时按星级使用默认外观 |
| `ResetSkillReserveEveryTime` | 角色释放 UB 后是否取消它的 SET。`true` 时每次释放后都要重新开启 SET，`false` 时 SET 一直保留 |
| `AdvantageAndBreakdownBonusShows` | 是否播放活动加成演出。已支持的玩法没有这类加成，取值不影响推演 |
| `MultiTargetFirst` | 多目标登场动画是否已经播放过的设备记录。是否播放只由 `PlayMultiTargetAppearance` 决定，取值不影响推演 |
| `TalentFormationBonusFirst` | 开场时的属性编成加成演出记录。true 表示已经播放过。 |
| `TalentFormationBonusConfirm` | 属性编成加成演出偏好。0 每次播放，1 不播放，2 每日一次。省略或 null 按 1 处理。选择 2 时，只在 `TalentFormationBonusFirst=false` 时允许播放。是否触发还取决于队伍加成和波次。离线推演保留暂停、标记写入与结束回调，省略画面和实际播放时长。 |
| `PlayMultiTargetAppearance` | 本场是否播放多目标登场动画，缺省为 false |
| `UbSkipMode` | 跳过己方 UB 演出，缺省为 false。开启后，黑幕期间一次 Update 可推进多个战斗帧。同一请求的各局沿用该设置。 |
| `PlayUbCutIn` | 己方 UB 影片偏好，缺省为 false。true 对应每次播放，false 对应关闭。与 `UbSkipMode` 分开设置。允许播放且有影片时，在扣能量前选定黑幕目标，可能改变随机选目标的时点。离线推演保留回调顺序，省略画面和播放时长。 |

### Battles

| 字段 | 必需 | 说明 |
| --- | --- | --- |
| `Party` | 是 | 5 格角色 ID，0 为空位。公会战、训练场和竞技场填 `Player.unit_list` 中的角色，训练场支援格填 1；黎明界填 `Labyrinth.unit_list` 中的角色 |
| `Opening` | 是 | `{Auto, Speed, SetUnits}`：开场 AUTO、速度、开场开启 SET 的本队角色 |
| `Seed` | 是 | 本场 seed，取服务器开战响应下发的值 |
| `Operations` | 否 | 战斗中的操作，仅公会战和训练场；格式见 [战斗中操作](embedding.md#战斗中操作) |
| `Opponent` | 仅 PvP | 本局防守队；普通竞技场与公主竞技场的来源不同，见下文 |

至少一格非空（黎明界 EX 的第 1、2 队可以全空，表示不出战）。

开场设置的含义：

- `Speed` 为 1 不加速，2 加速，4 选择四倍速。训练场、黎明界和竞技场允许四倍速。公会战由 `quad_speed` 决定是否允许。
- 竞技场按处理器规定的 30 帧运行。其它玩法在四倍速生效时按 30 帧运行，否则按 `Settings.FrameRate`。
- 允许 SET 的玩法用 `SetUnits` 指定开场就开启 SET 的角色；竞技场必须为空。

### ClanBattle

公会战和训练场。

| 字段 | 必需 | 说明 |
| --- | --- | --- |
| `clan_battle_id`、`phase`、`order_num` | 是 | 期次、阶段、BOSS 序号 1～5 |
| `kind` | 是 | `clan`（公会战）或 `trial`（训练场） |
| `lap_num` | 否 | 仅 `clan`。周目；省略时按该阶段最后一档周目建场。早期期次（1001～1010 第 1 阶段、1067 第 2 阶段）的场景随周目变化，模拟这些期次时需要填写 |
| `boss_hp` | 否 | 仅 `clan`。`{max_hp, current_hp}`，`0 < current_hp ≤ max_hp`；省略为满血 |
| `limit_time` | 否 | 仅 `clan`。整数秒，`1 ≤ limit_time ≤ 当期标准时限`；省略为当期标准时限 |
| `quad_speed` | 否 | 仅 `clan`。是否允许四倍速（模拟战且最高速度为 4），缺省为 false。为 false 时 `Opening.Speed` 填 4 按 2 处理 |
| `infinity_hp` | 否 | 仅 `trial`。BOSS 不死模式，缺省为 false |
| `support` | 否 | 仅 `trial`。`{unit_id, unit_data}`，`unit_data` 取 `trial_battle/support_unit_list` 的 `support_unit_list[].unit_data`；`Party` 中以 1 标记支援格 |

公会战的正式战与模拟战在战斗中没有区别，请求统一按普通地图建场。公会战不支持借人。

### Labyrinth

见 [黎明界](labyrinth.md)。

### 竞技场

`BattleRunner.Run`、Runner 的 `run` 或 Worker 的 `create(request)` 使用各自的竞技场处理器运行。只准备第 `index` 局（从 0 起）的双方角色、队伍强化与场景参数，可调用 `ArenaBattlePreparer.Prepare(request, resources, index)`。`ArenaBattlePreparer.PrepareInputs(request, resources, index)` 返回可直接交给 `BattleSession.Create` 的完整单局产品和执行设置。

`runner validate` 准备所有已提供的队伍，并按部署版本核对双方实际装备的 EX ID。

| 玩法段 | Battles | 每局 Opponent |
| --- | --- | --- |
| `Arena` | 1 局 | `arena_deck`：选中对手的完整角色数组，不是排名页的展示角色 |
| `GrandArena` | 2～3 局 | 对应开战响应的 `wave_info_list` 条目，使用 `wave_num`、`seed`、`vs_user_arena_deck`。按 1 起始局号放入对应的 Battles，seed 必须与该局一致 |

玩法段均需 `opponent_team_level`；可直接提供 `versus_princess_knight_info` 和 `versus_unit_role_list`。己方队伍取 `Player.unit_list`，出战 EX 装备的序列号必须能在 `Player.user_ex_equip` 中解析。防守方使用对手随角色提供的剧情加成与直接 EX 装备 ID，不需要对方账号历史，也不使用己方库存或会战限级。

两边可以上同一角色，养成和实例独立；PJJC 同一侧跨队不得重复角色。每局强制 AUTO、无 SET 或战斗中操作，处理器为 30 FPS、90 秒。PJJC 每局独立建场，不继承 HP、TP 或 RNG；先得两胜结束，超时计守方胜。两局打成 1:1 而未提供第三队时，没有整场胜负。

按已有逐局结果选择下一队时可用 `PrepareNext(request, resources, completedWaves)`：已决胜返回 null，1:1 缺少第三队时报错。直接准备指定局不需要此前各局的状态。

准备示例：[普通竞技场](../examples/battles/arena.json)、[公主竞技场](../examples/battles/grand-arena.json)。

## 校验

两份 schema 都由读取请求的代码生成，可用于编辑器补全和预检查。masterdata 引用和字段之间的一致性由 OpenPCR 读取请求时检查；`runner validate` 进一步完成准备阶段，见 [Runner](tools/runner.md#validate)。
