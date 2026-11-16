# 战斗请求

所有玩法使用同一种请求 `openpcr-battle/v2`。一份请求描述一个战斗序列：公会战、训练场和黎明界普通／困难关卡是一场，黎明界 EX 是至多三队的整场挑战。结果格式见 [战斗结果](results.md)，黎明界特有的字段见 [黎明界](labyrinth.md)。

## 结构

```jsonc
{
  "Schema": "openpcr-battle/v2",
  "MasterVersion": "202611101034",   // 资源版本号，对应 <resources>/masterdata/<版本>_unhashed.db
  "Player":   { },                   // 己方账号：养成与功能开关
  "Settings": { },                   // 设备本地设置，整份请求共用
  "Battles":  [ { "Party": [100101, 0, 0, 0, 0], "Opening": { "Auto": false, "Speed": 1, "SetUnits": [] }, "Seed": 12345 } ],
  "ClanBattle": { }                  // 或 "Labyrinth": { }，二者恰好一个
}
```

`Player`、`ClanBattle`、`Labyrinth` 及其成员沿用游戏服务器响应的字段名（snake_case），可以把抓到的响应对象直接放进对应位置；OpenPCR 只读取下文列出的字段，其余字段被忽略。根对象、`Settings`、`Battles[i]`、`Opening`、`Releases` 是 OpenPCR 自己的对象（PascalCase），出现未知字段时拒绝。任意层的重复键都被拒绝。

敌人、时限和背景由玩法段的场景 ID 从 masterdata 推导，请求不能覆盖。只出现在结算请求里的值（`battle_log_id`、`viewer_id`、`enter_id` 等）不是输入。

完整示例见 [examples/battles](../examples/battles/)，JSON Schema 见 [schemas](schemas/)。

## Player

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

## Releases

四项功能是否已开放，由调用方根据服务器响应得出布尔值：

| 字段 | 判断方法 | 影响 |
| --- | --- | --- |
| `ChangeRarity` | `load/index` 的 `chr ≥ 1` 且服务器时间 ≥ `chr` | 5 星角色是否按非 0 的 `battle_rarity` 计算 |
| `SkillLevelSync` | `cbslf ≥ 1` 且服务器时间 ≥ `cbslf` | 公会战限级时 UB 等级是否同步 |
| `SlipDamageLogBarrier` | `sdlb ≥ 1` 且服务器时间 ≥ `sdlb` | 普攻以外的伤害是否受对数盾约束 |
| `KnightEnhance` | 主线 2-6 已通关：`home/index` 的 `quest_list` 里 11002006 的 `clear_flg > 0` | 天赋编成加成与天赋弱点倍率 |

服务器时间取响应的 `data_headers.servertime`。`KnightEnhance` 还要求玩家等级达到开放等级，二者矛盾时请求被拒绝。

## Settings

设备本地设置，没有对应的服务器字段。除 `PlayMultiTargetAppearance` 外都必须写出。

| 字段 | 说明 |
| --- | --- |
| `FrameRate` | 设备的战斗帧率设置，30 或 60 |
| `ApplyOtherUserSkins` | 是否显示其他玩家角色的皮肤 |
| `ResetSkillReserveEveryTime` | 每场重置 SET 预约 |
| `AdvantageAndBreakdownBonusShows`、`MultiTargetFirst`、`TalentFormationBonusFirst` | 战斗设置页的对应开关 |
| `PlayMultiTargetAppearance` | 本场是否播放多目标登场动画，缺省为 false |

## Battles

| 字段 | 必需 | 说明 |
| --- | --- | --- |
| `Party` | 是 | 5 格角色 ID，0 为空位。公会战、训练场填 `Player.unit_list` 中的角色，训练场支援格填 1；黎明界填 `Labyrinth.unit_list` 中的角色 |
| `Opening` | 是 | `{Auto, Speed, SetUnits}`：开场 AUTO、速度、开场开启 SET 的本队角色 |
| `Seed` | 是 | 本场 seed，取服务器开战响应下发的值 |
| `Operations` | 否 | 战斗中的操作，仅公会战和训练场；格式见 [战斗中操作](embedding.md#战斗中操作) |

至少一格非空（黎明界 EX 的第 1、2 队可以全空，表示不出战）。

开场设置的含义：

- `Speed` 为 1 不加速，2 加速，4 选择四倍速。四倍速只在允许时生效：黎明界允许，公会战按 `quad_speed`，训练场不允许。
- 四倍速生效时本场按 30 帧运行，否则按 `Settings.FrameRate`。
- UB SET 模式始终开启；`SetUnits` 是开场就开启 SET 的角色。

## ClanBattle

公会战和训练场。

| 字段 | 必需 | 说明 |
| --- | --- | --- |
| `clan_battle_id`、`phase`、`order_num` | 是 | 期次、阶段、BOSS 序号 1～5 |
| `kind` | 是 | `clan`（公会战）或 `trial`（训练场） |
| `lap_num` | 否 | 仅 `clan`。周目；省略时按该阶段最后一档周目建场。早期期次（1001～1010 第 1 阶段、1067 第 2 阶段）的场景随周目变化，模拟这些期次时需要填写 |
| `boss_hp` | 否 | 仅 `clan`。`{max_hp, current_hp}`，`0 < current_hp ≤ max_hp`；省略为满血 |
| `quad_speed` | 否 | 仅 `clan`。允许四倍速（模拟战且最高速度为 4） |
| `infinity_hp` | 否 | 仅 `trial`。BOSS 不死模式 |
| `support` | 否 | 仅 `trial`。`{unit_id, unit_data}`，`unit_data` 取 `trial_battle/support_unit_list` 的 `support_unit_list[].unit_data`；`Party` 中以 1 标记支援格 |

公会战的正式战与模拟战在战斗中没有区别，请求统一按普通地图建场。公会战不支持借人。

## Labyrinth

见 [黎明界](labyrinth.md)。

## 校验

[battle-request.schema.json](schemas/battle-request.schema.json) 由读取请求的代码生成，可用于编辑器补全和预检查。masterdata 引用和字段之间的一致性由 OpenPCR 读取请求时检查；`BattleEditor validate` 会进一步完成整个准备阶段，见 [BattleEditor](tools/battle-editor.md)。
