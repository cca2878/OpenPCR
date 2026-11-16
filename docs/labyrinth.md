# 黎明界

黎明界使用 [战斗请求](requests.md) 的 `Labyrinth` 段；`Player`、`Settings`、`Battles` 的写法与其它玩法相同。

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

- 缺失字段取 0 或 null；`battle_rarity` 为 0 时按 `unit_rarity` 计算。
- `bonus_param` 缺失或为 null 时没有加成，为空表 `[]` 时是全零加成，为对象时按服务器字段名读取。
- `unit_param`、`power` 等计算结果不读取，属性和技能按 masterdata 重新计算。
- NPC 不受公会战限级影响。同 ID 的 USER 与 NPC 各自独立计算。

## 开场设置

每场使用自己的 `Opening`（开场 AUTO、速度、开场开启 SET 的角色），设置不跨场继承。黎明界没有战斗中操作，`Operations` 必须为空。

## EX 整场挑战

EX 按开局输入、各队编成和 seed 逐队运行：

1. 第 0 队从关卡的初始敌人状态开始。
2. 每队结束后，按本队结算得出下一队开始时的状态：敌人 HP 与 TP、已死亡的敌人、各队的波次结果、己方各队的 HP 与 TP。
3. 本队胜利、已打完最后一队，或下一队编成为空时，整场结束。

`Battles` 少于三项时，缺的队视为空编成。

从中途某队开始推演时，把该队开始时的状态填入 `start_state`，`PartyIndex` 指明队号，`Battles` 仍按队号排列。每队结果里的 `Next` 就是下一队的开始状态，可以直接作为 `start_state` 使用，从任意一队分支。状态的完整结构见 [schema](schemas/battle-request.schema.json) 中的 `LabyrinthExState`；HP、伤害和 viewer ID 为 int64，己方 TP 为 double。

## 最小请求

用 [BattleEditor](tools/battle-editor.md) 的预设可以生成基础请求，所列角色声明为持有的 USER 角色：

```bash
editor create --resources /data/openpcr-resources --master-version 202611101034 --preset labyrinth-basic \
  --units 100101,100201 --quest-id 770110101 --difficulty 2 --output labyrinth.json
```

手写时，`Labyrinth` 段如下：

```json
"Labyrinth": {
  "quest_id": 770110101, "difficulty": 1, "alpha_rupee": 0,
  "unit_list": [{ "unit_id": 100101, "unit_type": 1 }],
  "relic_list": [], "labyrinth_enhance_node_list": []
}
```

EX 请求把 `quest_id` 换成 EX 关卡，并按队列出 `Battles`：

```json
"Battles": [
  { "Party": [100101, 0, 0, 0, 0], "Opening": { "Auto": false, "Speed": 1, "SetUnits": [] }, "Seed": 12345 },
  { "Party": [100201, 0, 0, 0, 0], "Opening": { "Auto": true, "Speed": 2, "SetUnits": [100201] }, "Seed": 12346 },
  { "Party": [0, 0, 0, 0, 0], "Opening": { "Auto": false, "Speed": 1, "SetUnits": [] }, "Seed": 12347 }
]
```

完整请求见 [labyrinth-normal.json](../examples/battles/labyrinth-normal.json) 和 [labyrinth-ex.json](../examples/battles/labyrinth-ex.json)。EX 示例的第 0 队落败后由第 1 队接战，第 2 队为空，整场结束。

## 结果

运行方式与其它玩法相同。结果的公共部分见 [战斗结果](results.md)，黎明界特有的部分：

- 普通／困难关卡：`Battles[0].Settlement` 为 `openpcr-labyrinth-settlement/v2`，包含 `QuestId`、`RemainTime`（毫秒）、`AutoClear`、己方 `Hp` 列表。
- EX：每队一项，`Settlement` 为 `openpcr-labyrinth-ex-settlement/v2`，包含队号、是否最终队和敌我状态；`Next` 是下一队的开始状态。整场结束后，`Outcome` 是整场的最终结算：`QuestId`、`Waves`、`Enemies`、`AutoClear`。
- 某队用完帧预算时，该队 `Completed` 为 false，序列停在该队。

Worker 的 `prepare` 只接受单场请求，整场 EX 用 `create` 直接创建；C# 中用 `BattleSequence` 运行整场 EX，见 [嵌入使用](embedding.md)。
