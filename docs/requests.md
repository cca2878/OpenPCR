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
  "MasterVersion": "202611101034",   // 资源版本号，对应 <resources>/masterdata_<版本>.db 与 prefab_<版本>.db
  "Scenario": {
    "Mode": "ClanBattle",            // ClanBattle、Arena、GrandArena、Labyrinth
    "Player": { },                   // BattlePlayer：账号范围的输入
    "Settings": { },                 // BattleDeviceSettings：设备本地设置
    "ClanBattle": { "ClanBattleId": 1092, "Phase": 1, "OrderNum": 2, "Mode": "Trial" },
    "Battle": { "Party": { "Slots": [ { }, null, null, null, null ] }, "Opening": { "Auto": false, "Speed": 1, "SetUnits": [] }, "Seed": 12345 }
  }
}
```

`Scenario` 是 C# 的 `BattleScenario`，各玩法的字段就是对应类型的成员：

| Mode | C# 类型 | 玩法字段 |
| --- | --- | --- |
| `ClanBattle` | `ClanBattleRequest` | `ClanBattle`（期次、阶段、BOSS 序号、`Mode`：`Clan` 或 `Trial`，以及 `LapNum`、`BossHp`、`LimitTime`、`QuadSpeed`、`InfinityHp`）；`Battle`：`Party`、`Opening`、`Seed`、可选 `Operations`；可选 `Map`：本期会战地图，省略时取部署的 masterdata |
| `Arena` | `ArenaRequest` | `Party`；`Opponent`：`TeamLevel`、`Party`、可选 `Enhancements`；`Seed`；`Speed` |
| `GrandArena` | `GrandArenaRequest` | `OpponentTeamLevel`；`Battles`：2～3 个 `{Attackers, Defenders, Seed, Speed}`；可选 `OpponentEnhancements` |
| `Labyrinth` | `LabyrinthRequest` | `Labyrinth`：`QuestId`、`Difficulty`、`AlphaRupee`、`Roster`、`Relics`、`EnhanceNodes`、可选 `OtherOwned`、`StartState`；`Battles`：1～3 个 `{Party, Opening, Seed}`，`Party` 是 `Roster` 中的角色 ID |

- 任意对象出现未知字段、重复键或缺少必需字段时请求被拒绝。没有默认值的成员必须写出，可空的写 `null`；有默认值的成员可以省略。
- 枚举写名字，例如 `"Trial"`、`"Npc"`、`"MANUAL"`。
- 竞技场没有开场设置：每局强制 AUTO、无 SET 和战斗中操作，只写 `Seed` 和 `Speed`。
- 各字段的取值范围和玩法规则与 [v2](#v2) 的对应字段相同。

### 角色与队伍

`Party` 是 `BattleParty`：`Slots` 按编队顺序最多 5 格，`null` 是空位。训练场支援写在空格上：`SupportSlot`（从 0 起）与 `Support`（支援角色的轻量数据）一起给出。

角色是 `BattleCharacter`：`Id`、`Level`、`Rarity`、`Rank`、`Skills` 必需；`BattleRarity`、`ExceedStage`、`ResistStatusId`、`ResistVariationId`、`UnlockRarity6`、`Skin`、`Bonus`、`Equipment`、`UniqueEquipment`、`ExEquipment`、`ClanExEquipment` 可省略，省略时为 0、null 或空表。`Skills` 有两种：

```jsonc
{ "Kind": "Levels", "UnionBurst": 100, "Main": [98, 95], "Ex": [90] }   // 按槽的等级；省略 Main、Ex 时各槽都用 UnionBurst 的等级，0 表示未学
{ "Kind": "Exact", "UnionBurst": [{ "SkillId": 1001001, "SkillLevel": 100, "SlotNumber": 0 }], "Main": [ ], "Ex": [ ] }   // 指定技能 ID
```

`Levels` 按部署的 `unit_skill_data`、星级、专武和等级解析技能；服务器数据带有技能身份，转换时使用 `Exact`。两种都可带 `Free`（自由技能）。

### 与 v2 的对应

| v2 | v3 |
| --- | --- |
| `Player.user_info.team_level`、`errm` | `Player.TeamLevel`、`EnergyRecoveryRateMax` |
| `Player.ini_setting.log_barrier`、`battle_log_type` | `Player.DamageBarrier`、`LogSwitches` |
| `Player.read_story_ids`、`user_ex_equip` | `Player.ReadStoryIds`、`ExInventory` |
| `Player.princess_knight_info`、`unit_role_list` | `Player.Enhancements`：`PrincessKnight`、`Roles` |
| `Player.unit_list` 与 `Battles[i].Party` 中的 ID | 角色直接写在 `Party.Slots` |
| `ClanBattle.support` 与 `Party` 中的 1 | `Party.SupportSlot` 与 `Party.Support` |
| `ClanBattle.kind`、`boss_hp`、`limit_time` | `ClanBattle.Mode`、`BossHp`、`LimitTime` |
| `Labyrinth.unit_list` | `Labyrinth.Roster`：`{Character, Source}`，`Source` 为 `Player` 或 `Npc` |
| `Labyrinth.relic_list`、`labyrinth_enhance_node_list`、`start_state` | `Labyrinth.Relics`、`EnhanceNodes`、`StartState` |
| `Arena`／`GrandArena` 的 `opponent_team_level`、`versus_*` 与每局 `Opponent` | `Opponent`；`OpponentTeamLevel`、`OpponentEnhancements` 与每局 `Defenders` |

`upgrade` 输出与 v2 请求运行结果相同的 v3 文档。从游戏服务器的响应生成 `Player`、角色、黎明界上下文和对手，见 [嵌入使用](embedding.md#从服务器响应生成输入) 和 [Runner](tools/runner.md#import)。

完整示例见 [examples/battles](../examples/battles/)，JSON Schema 见 [battle-document.schema.json](schemas/battle-document.schema.json)。

## v2

```jsonc
{
  "Schema": "openpcr-battle/v2",
  "MasterVersion": "202611101034",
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
| `ini_setting.battle_log_type` | 是 | `load/index` | 战斗日志各类型的开关，值为 1 开启 |
| `ini_setting.log_barrier` | 是 | `load/index` | `coefficient`、`threshold` |
| `errm` | 是 | `load/index` | TP 回复上限 |
| `Releases` | 是 | 由调用方得出 | 四个功能开关，见 [Releases](#releases) |
| `princess_knight_info` | 否 | `load/index` | 天赋与队伍技能；省略时没有天赋加成 |
| `user_ex_equip[]` | 装了 EX 装备时 | `load/index` | 按 `serial_id` 解析角色的 EX 装备 |

`unit_list[]` 的角色字段：

| 字段 | 必需 | 说明 |
| --- | --- | --- |
| `id`、`unit_rarity`、`unit_level`、`promotion_level` | 是 | |
| `union_burst`、`main_skill`、`ex_skill`、`free_skill` | 是 | 技能条目 `{skill_id, skill_level, slot_number}`，可为空表 |
| `equip_slot` | 是 | `{is_slot, id, enhancement_level, enhancement_pt, rank}`；`is_slot` 接受布尔或 0／1 |
| `battle_rarity`、`exceed_stage`、`resist_status_id`、`resist_variation_id` | 否 | 缺省为 0 |
| `unique_equip_slot`、`ex_equip_slot`、`cb_ex_equip_slot` | 否 | 缺省为空 |
| `skin_data`、`unlock_rarity_6_item` | 否 | 缺省为 null |

`unit_param`、`power` 等服务器计算的属性不读取；OpenPCR 从养成字段和 masterdata 重新计算。

### Releases

四项功能是否已开放，由调用方根据服务器响应得出布尔值：

| 字段 | 判断方法 | 影响 |
| --- | --- | --- |
| `ChangeRarity` | `load/index` 的 `chr ≥ 1` 且服务器时间 ≥ `chr` | 5 星角色是否按非 0 的 `battle_rarity` 计算 |
| `SkillLevelSync` | `cbslf ≥ 1` 且服务器时间 ≥ `cbslf` | 公会战限级时 UB 等级是否同步 |
| `SlipDamageLogBarrier` | `sdlb ≥ 1` 且服务器时间 ≥ `sdlb` | 普攻以外的伤害是否受对数盾约束 |
| `KnightEnhance` | 主线 2-6 已通关：`home/index` 的 `quest_list` 里 11002006 的 `clear_flg > 0` | 天赋编成加成与天赋弱点倍率 |

服务器时间取响应的 `data_headers.servertime`。`KnightEnhance` 还要求玩家等级达到开放等级，二者矛盾时请求被拒绝。

### Settings

设备本地设置，没有对应的服务器字段。除 `PlayMultiTargetAppearance` 外都必须写出。

| 字段 | 说明 |
| --- | --- |
| `FrameRate` | 设备的战斗帧率设置，30 或 60 |
| `ApplyOtherUserSkins` | 是否显示其他玩家角色的皮肤 |
| `ResetSkillReserveEveryTime` | 每场重置 SET 预约 |
| `AdvantageAndBreakdownBonusShows`、`MultiTargetFirst`、`TalentFormationBonusFirst` | 战斗设置页的对应开关 |
| `PlayMultiTargetAppearance` | 本场是否播放多目标登场动画，缺省为 false |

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

- `Speed` 为 1 不加速，2 加速，4 选择四倍速。四倍速只在允许时生效：黎明界允许，公会战按 `quad_speed`，训练场不允许。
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
| `quad_speed` | 否 | 仅 `clan`。允许四倍速（模拟战且最高速度为 4） |
| `infinity_hp` | 否 | 仅 `trial`。BOSS 不死模式 |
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
