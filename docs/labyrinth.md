# 黎明界

黎明界的 v3 请求是 `Mode: "Labyrinth"`，字段与下文 v2 的对应关系见 [战斗请求](requests.md#与-v2-的对应)；本页按 v2 的写法说明字段来源和 EX 规则。v3 的 `Labyrinth.StartState` 与结果中的 `Next` 使用成员名，v2 的 `start_state` 沿用服务器字段名。从 `labyrinth/top`、`labyrinth/resume` 直接生成上下文见 [嵌入使用](embedding.md#从服务器响应生成输入)。

v2 请求使用 [战斗请求](requests.md) 的 `Labyrinth` 段；`Player`、`Settings`、`Battles` 的写法与其它玩法相同。

- 普通和困难关卡：`Battles` 恰好一项，一份请求描述一场战斗。
- EX 关卡：`Battles` 为一到三项，一份请求描述整场 EX 挑战，OpenPCR 在同一进程里逐队运行，队与队之间的交接按客户端规则完成。

关卡类型由 `quest_id` 决定，`Battles` 的项数与关卡类型不符时请求被拒绝。敌人、时限和背景由关卡和难度从 masterdata 推导。

## 字段来源

| 请求字段 | 来源 | 说明 |
| --- | --- | --- |
| `Labyrinth.quest_id` | `labyrinth/resume` 的 `status.quest_id`，或玩家选择的关卡 | |
| `Labyrinth.difficulty` | `labyrinth/top` 的 `difficulty` | |
| `Labyrinth.alpha_rupee` | `labyrinth/resume` 的 `alpha_rupee` | |
| `Labyrinth.unit_list[]` | `labyrinth/resume` 的 `unit_list[]` | `unit_id`、`unit_type`（USER=1、NPC=2）；NPC 另需 `unit_data` |
| `Labyrinth.relic_list[]` | `labyrinth/resume` 的 `relic_list` | `relic_id`、`effected_count`、`enable`，保持服务器顺序 |
| `Labyrinth.labyrinth_enhance_node_list` | `labyrinth/top` 的同名字段 | 强化节点 ID |
| `Labyrinth.start_state` | 可选 | 从 EX 中途某队开始，见下文 |
| `Battles[0].Seed`（普通／困难） | `labyrinth/battle_start` 的 `seed` | |
| `Battles[i].Seed`（EX） | `labyrinth/boss_battle_start` 的 `seed_list` | 按队号取用。`seed_list` 只含非空编队：第 1、2 队为空时只返回一项，`Battles` 也只列出这些队 |
| `Battles[i].Party`、`Opening` | 玩家的编成与开场设置 | EX 编成在开局前经 `labyrinth/update_deck` 同步，开局后不能更换 |

`unit_list` 是持有角色的完整列表。遗物和强化效果按持有数量、职能和属性计数，不只看上场的五人。

USER 角色的养成取 `Player.unit_list` 中的同 ID 角色，必须存在。NPC 的 `unit_data` 原样使用服务器对象：

- `id` 必须等于成员的 `unit_id`。还需提供 `unit_rarity`、`unit_level`、`promotion_level`、`union_burst`、`main_skill`、`ex_skill`、`free_skill` 和 `equip_slot`。可选字段见[角色输入](requests.md#player)。`battle_rarity` 为 0 时按 `unit_rarity` 计算。
- `bonus_param` 缺失或为 null 时没有加成，为空表 `[]` 时是全零加成，为对象时按服务器字段名读取。
- `unit_param`、`power` 等计算结果不读取，属性和技能按 masterdata 重新计算。
- NPC 不受公会战限级影响。同 ID 的 USER 与 NPC 各自独立计算。
- NPC 的 `unit_data.connect_rank` 只能省略或为 0。`unit_data.connect_rank_limit` 可以省略、填 0 或填初始上限 3。v3 在 `Source` 为 `Npc` 的 `Labyrinth.Roster[]` 成员上填写 `ConnectRankLimit`。提供 3 时，准备阶段校验 NPC 配方的等级和专武特化均未启用，并核对该值与主数据的首档上限一致。上限随角色保留，不增加属性或队伍加成。

## 开场设置

每场使用自己的 `Opening`（开场 AUTO、速度、开场开启 SET 的角色）。黎明界没有战斗中操作，`Operations` 必须为空。

同一次 EX 挑战连续换队时，属性编成加成演出播放后，下一队沿用已播放标记。该标记只在当前序列中保留。用 `start_state` 独立续接时，在 [Settings](requests.md#settings) 中显式给出续接队开场的 `TalentFormationBonusFirst`。

## EX 整场挑战

EX 按开局输入、各队编成和 seed 逐队运行：

1. 第 0 队从关卡的初始敌人状态开始。
2. 每队结束后，按本队结算得出下一队开始时的状态：敌人 HP 与 TP、已死亡的敌人、各队的波次结果、己方各队的 HP 与 TP。
3. 本队胜利、已打完最后一队，或下一队编成为空时，整场结束。

`Battles` 少于三项时，缺的队视为空编成。

从中途某队开始推演时，把该队开始时的状态填入 `start_state`，`PartyIndex` 指明队号，`Battles` 仍按队号排列。每队结果里的 `Next` 就是下一队的开始状态，可以直接作为 `start_state` 使用，从任意一队分支。状态的完整结构见 [schema](schemas/battle-request.schema.json) 中的 `LabyrinthExState`；HP、伤害和 viewer ID 为 int64，己方 TP 为 double。

## 最小请求

v3 请求的 `Labyrinth` 与 `Battles` 如下，`Roster` 中的角色直接写出养成，`Source` 区分持有角色和 NPC：

```json
"Labyrinth": {
  "QuestId": 770110101, "Difficulty": 1, "AlphaRupee": 0,
  "Roster": [
    { "Source": "Player", "Character": { "Id": 100101, "Level": 100, "Rarity": 3, "Rank": 1, "SkillLevels": { "UnionBurst": 100 } } }
  ],
  "Relics": [], "EnhanceNodes": []
},
"Battles": [
  { "Party": [100101, 0, 0, 0, 0], "Opening": { "Auto": false, "Speed": 1, "SetUnits": [] }, "Seed": 12345 }
]
```

EX 请求把 `QuestId` 换成 EX 关卡，在 `Roster` 中补入第 2 队使用的角色，例如 `{ "Source": "Player", "Character": { "Id": 100201, "Level": 100, "Rarity": 3, "Rank": 1, "SkillLevels": { "UnionBurst": 100 } } }`。然后按队列出 `Battles`。

```json
"Battles": [
  { "Party": [100101, 0, 0, 0, 0], "Opening": { "Auto": false, "Speed": 1, "SetUnits": [] }, "Seed": 12345 },
  { "Party": [100201, 0, 0, 0, 0], "Opening": { "Auto": true, "Speed": 2, "SetUnits": [100201] }, "Seed": 12346 },
  { "Party": [0, 0, 0, 0, 0], "Opening": { "Auto": false, "Speed": 1, "SetUnits": [] }, "Seed": 12347 }
]
```

完整请求见 [labyrinth-normal.json](../examples/battles/labyrinth-normal.json) 和 [labyrinth-ex.json](../examples/battles/labyrinth-ex.json)。EX 示例的第 0 队落败后由第 1 队接战，第 2 队为空，整场结束。v2 写法见 [tests/data/v2](../tests/data/v2/) 中的同名请求。

## 结果

运行方式与其它玩法相同。结果的公共部分见 [战斗结果](results.md)，黎明界特有的部分：

- 普通／困难关卡：`Battles[0].Settlement` 为 `openpcr-labyrinth-settlement/v2`（v3 结果中 `Kind` 为 `Labyrinth`），包含 `QuestId`、`RemainTime`（毫秒）、`AutoClear`和双方 `Hp` 列表。己方 `ViewerId` 为 1，敌方为 0，按先己方后敌方的顺序列出。
- EX：每队一项，`Settlement` 为 `openpcr-labyrinth-ex-settlement/v2`（v3 结果中 `Kind` 为 `LabyrinthEx`），包含队号、是否最终队和敌我状态；`Next` 是下一队的开始状态。整场结束后，`Outcome` 是整场的最终结算：`QuestId`、`Waves`、`Enemies`、`AutoClear`。
- 某队用完帧预算时，该队 `Completed` 为 false，序列停在该队。

Worker 的 `prepare` 只接受单场请求，整场 EX 用 `create` 直接创建；C# 中用 `BattleSequence` 运行整场 EX，见 [嵌入使用](embedding.md)。
