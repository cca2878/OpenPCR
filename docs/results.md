# 战斗结果

结果的版本与请求相同：v3 请求得到 `openpcr-battle-result/v3`，v2 请求得到 `openpcr-battle-result/v2`。Runner 的 `run` 把结果写到 stdout，Worker 的 `result` 命令返回同一结构。v2 的部分枚举编码取决于调用入口。下文的 [Battle](#battle)、[Settlement](#settlement) 和帧预算等说明两个版本共用。

## v3

```jsonc
{
  "Schema": "openpcr-battle-result/v3",
  "Mode": "GrandArena",              // 与请求的 Scenario.Mode 相同：ClanBattle、ClanTrial、Arena、GrandArena、Labyrinth
  "Status": "Completed",             // Running、ReadyToAdvance、Completed、FrameLimitReached、MissingParty、Faulted
  "Battles": [ { "Index": 0, "Battle": { }, "Settlement": { "Kind": "Arena" }, "Next": null } ],
  "Outcome": { "Kind": "ArenaSeries", "AttackerWins": 2, "DefenderWins": 0 },
  "Engine": { "Version": "2.0.0", "GameTarget": "cn/12.6.1" }
}
```

C# 的 `BattleRunner.Run(BattleDocument, ...)` 返回 `BattleResultDocument`，`ToJson()` 写出这个文档；库序列的结果用 `BattleResultDocument.From(scenario, sequence.ReadResult())` 转换。

- `Status` 是整个序列的状态。`FrameLimitReached` 表示某场用完帧预算；公主竞技场两局 1:1 而未提供第三队时为 `MissingParty`，结果照常写出。
- `Settlement` 和 `Outcome` 用 `Kind` 标明类型：结算为 `ClanBattle`、`Arena`、`Labyrinth`（普通／困难）或 `LabyrinthEx`，整场结局为 `ArenaSeries` 或 `LabyrinthExFinish`。结算内不再嵌套自己的版本号。
- `Engine` 记录产生结果的 OpenPCR 版本和游戏目标，见 [版本](versioning.md#查看版本)。旧 v3 文件缺少该字段时，读取后为 `null`，再次写出时仍省略。旧版严格读取器会拒绝新字段，向它们提供结果时可用 `(result with { Engine = null }).ToJson()`。
- 枚举写名字，例如 `ClearTypes` 为 `"MANUAL"`。`Next` 的字段名与请求的 `Labyrinth.StartState` 相同，可以直接作为下一份请求的起始状态。

Runner 的退出码：0 序列完成，3 某场用完帧预算，1 其它状态和错误。

## v2

一份 v2 请求的运行结果是 `openpcr-battle-result/v2`。C# 的 `BattleRunner.Run(BattleRequest, ...)` 返回同一结构，库序列的结果通过 `BattleRunResult.From(sequence.ReadResult())` 转为这个文档。

```jsonc
{
  "Schema": "openpcr-battle-result/v2",
  "Completed": true,                 // 整个序列已经结束
  "Battles": [ { "Index": 0, "Battle": { }, "Settlement": { }, "Next": null } ],
  "Outcome": null                    // 黎明界 EX 的整场结算或公主竞技场的整场比分；其它玩法为 null
}
```

`Battles` 每场一项。`Next` 只用于黎明界 EX，见 [黎明界](labyrinth.md#结果)。`Next` 内层沿用服务器字段名。竞技场结算的 `Result` 写名称。黎明界 EX 的 `ClearTypes` 在 Runner 的 v2 输出中为数字，在 Worker 的 `result` 和 `sequence-state` 中为名称。

## Battle

| 字段 | 说明 |
| --- | --- |
| `Completed` | 本场已经正常结束（胜利、失败或时间到，且结束流程已走完） |
| `Result` | `WIN`、`LOSE`、`TIME_OVER` 等；是否结束以 `Completed` 为准 |
| `EngineFrame` | 宿主已经推进的帧数，即 `--max-engine-frames` 计数的对象 |
| `BattleFrame` | 战斗内部的帧号。UB 演出等暂停期间宿主照常推进，两者会不同，不能互相换算 |
| `TimeRemaining` | 战斗倒计时的剩余秒数 |
| `Units` | 开战时已在场的单位的终态 `{UnitId, Enemy, Hp, MaxHp, Energy}`，不含之后召唤出的单位 |
| `FrameRate` | 本场实际运行的帧率 |
| `SystemId` | 本场玩法的处理器 ID：公会战 107、训练场 909、黎明界 136、竞技场 401、公主竞技场 402 |
| `Csv` | 战斗日志，格式与客户端生成的日志相同。v3 用 `Scenario.Player.LogSwitches` 选择日志类型，v2 用 `Player.ini_setting.battle_log_type` |
| `RandomState` | 读取结果时的随机数状态 |
| `ScriptExceptions` | 战斗脚本中发生的异常，按发生顺序记录；没有异常时省略此字段，见下文 |

## Settlement

本场的结算，本场未完成时为 null。

| 玩法 | 内容 |
| --- | --- |
| 公会战、训练场 | `ClanBattleId`、`Phase`、`OrderNum`、`TotalDamage`、`Hp[{UnitId, ViewerId, Hp}]`、`Damage[{UnitId, ViewerId, Damage, Rarity}]` |
| 黎明界普通／困难 | `openpcr-labyrinth-settlement/v2`：`QuestId`、`RemainTime`（毫秒）、`AutoClear`、`Hp` |
| 黎明界 EX | `openpcr-labyrinth-ex-settlement/v2`：本队的队号、是否最终队、敌我状态 |
| 竞技场／公主竞技场 | `WaveNumber`（1 起始）、`Result`、`RemainTime`（毫秒）、逐单位 `Hp` 与 `Damage`。以 `Side`（attacker／defender）和 `UnitId` 区分镜像角色 |

公主竞技场决胜后，`Outcome` 包含 `AttackerWins` 和 `DefenderWins`。每局的数值结算止于客户端收集结果数据的位置，不模拟结果页面或服务器回执。

- 公会战的 `TotalDamage` 按首领开战与结算的 HP 差计算。训练场按首领最大 HP 与剩余 HP 的差计算，不死模式取首领累计伤害。攻击其它敌人时，逐角色 `Damage` 之和可能与 `TotalDamage` 不同。
- 公会战与训练场的 `Hp` 和 `Damage` 使用角色原始 ID，`Battle.Units` 使用战斗中的 ID。己方 `ViewerId` 为 1。训练场支援在 `Hp` 中为 1，在 `Damage` 中为 2。
- 黎明界普通和困难关卡的 `Hp` 依次列出己方（`ViewerId=1`）和敌方（`ViewerId=0`），排除召唤物、幻影和奖励敌人。

## 帧预算与完成

每场最多推进 `MaxEngineFrames` 个宿主帧（Runner 的 `--max-engine-frames`）。它是安全上限，不是战斗时限；UB 演出等暂停期间宿主帧照常增加，预算要留足余量，示例使用 20000。

某场用完预算仍未结束时，该场 `Battle.Completed` 为 false、`Settlement` 为 null，序列停在这一场。v3 结果的 `Status` 为 `FrameLimitReached`，v2 结果的 `Completed` 为 false。Runner 以退出码 3 表示这种情况。

## 脚本异常

战斗脚本在某一帧内抛出异常时，OpenPCR 记录它，中断这一帧中该段脚本剩余的语句，然后继续推进：已经写入的状态和随机数消耗保留原样，下一帧照常执行。

每条记录包含 `EngineFrame`、`BattleFrame`、`TimeRemaining`、`Callback`、`ExceptionType`、`Message` 和 `StackTrace`。同一场多次发生时分别记录；恢复检查点时，记录回到检查点时的状态。

无法确定出处的异常，以及输入、资源或 OpenPCR 自身的错误，不会被这样处理，而是直接让运行失败。

## 确定性

给定相同的请求、资源、运行设置和时钟，战斗日志与数值结算可重复。正常结算时，客户端在写入胜负前恢复本局播种前保存的随机数状态。此后读取的 `RandomState` 是恢复后的宿主状态，运行途中读取则反映当时的状态。比较包含该字段的完整结果时，还需要相同的播种前随机数状态。公主竞技场每局独立使用该局的 `Seed`。
