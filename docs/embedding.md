# 嵌入使用

OpenPCR 的主要用法是嵌入调用方自己的程序：搜索出刀轴、批量评估编成、从检查点分支推演。有两种方式：

| 方式 | 适用 | 入口 |
| --- | --- | --- |
| C# 库 | .NET 程序，需要最低开销或直接读取战斗对象 | 引用 `src/OpenPCR.Host/OpenPCR.Host.csproj` |
| Worker 子进程 | 任意语言 | `OpenPCR.Runner worker`，协议见 [Worker 协议](worker-protocol.md) |

两种方式的能力相同：运行整场、逐帧推进、替换战斗中操作、检查点、UB 决策探索。本页以 C# 说明这些能力，Worker 命令与 C# 方法一一对应。

## 引用

```xml
<ItemGroup>
  <ProjectReference Include="../OpenPCR/src/OpenPCR.Host/OpenPCR.Host.csproj" />
</ItemGroup>
```

目标框架为 .NET 10。主要类型在命名空间 `OpenPCR.Host`。运行时需要一个资源根，见 [资源准备](resources.md)。

## 运行整份请求

```csharp
using OpenPCR.Host;

var request = BattleRequest.Read("examples/battles/trial.json");     // 或 BattleRequest.Parse(json)
var options = new BattleRunOptions("/data/openpcr-resources", 20000); // 资源根、每场的宿主帧预算
BattleRunResult result = BattleRunner.Run(request, options);
Console.WriteLine(result.Battles[0].Battle.Result);
```

`BattleRunResult` 的字段见 [战斗结果](results.md)。`Run` 还接受进度回调 `Action<BattleProgress>`，每 60 个宿主帧调用一次。

## 逐场控制

`BattleSequence` 按请求逐场运行；黎明界 EX 每队一场，公主竞技场打到任一侧两胜：

```csharp
using var sequence = BattleSequence.Start(request, options);
sequence.Current.Step(400);         // 当前场推进至多 400 个宿主帧
if (sequence.CanAdvance) sequence.Advance();   // 当前队已结束，整场未决
BattleRunResult result = sequence.RunToEnd();
```

`Current` 是当前场的 `BattleSession`。切到下一队时，上一队的会话和检查点被释放。

## 单场会话

需要逐帧控制一场战斗时，先准备，再创建会话：

```csharp
var (inputs, execution) = BattlePreparer.Prepare(request, options.Resources);   // 公会战、训练场
// 竞技场指定单局可用 ArenaBattlePreparer.PrepareInputs(request, options.Resources, index)
// 黎明界普通／困难：var prepared = LabyrinthBattlePreparer.Prepare(request, options.Resources);
//                  然后使用 prepared.Inputs、prepared.Execution
using var session = BattleSession.Create(inputs, options, execution);

session.Step(600);
BattleProgress progress = session.Progress;   // EngineFrame、BattleFrame、TimeRemaining、Result
session.RunToEnd();                           // 运行到结束或用完帧预算
if (session.Completed)
{
    BattleResult battle = session.ReadBattleResult();
    ClanBattleSettlement settlement = session.ReadClanSettlement();   // 黎明界用 ReadLabyrinthSettlement()
}
```

竞技场单局用 `ReadArenaSettlement()` 读取结算。准备产品只能创建一次会话；再次运行同一局需重新准备。

`Exhausted` 表示已用完帧预算。准备阶段完成养成计算和资源检查；请求或资源有问题时在这里报错，不会等到建场。

`BattleSession.Create` 的可选参数：

| 参数 | 说明 |
| --- | --- |
| `execution` | 开场 AUTO、开场 SET 和战斗中操作；`BattleExecutionInputs.Manual()` 表示手动、无 SET、无操作 |
| `progress` | 进度回调 |
| `battleLogRows` | 战斗日志集合的观察回调，用于在战斗进行中读取日志 |
| `clock` | 宿主 Update 时钟，默认每秒 60 次。按指定的时间序列重放某次运行时使用，格式见 [battle-clock.schema.json](schemas/battle-clock.schema.json) |

## 战斗中操作

公会战和训练场可以在战斗中切换 AUTO、切换 SET 和手动放 UB：

```csharp
var operation = new PlayerOperation(PlayerOperationAnchor.BattleClock, At: 600, Kind: "manual_ub", UnitId: 100101);
session.ReplaceFutureOperations(new[] { operation });
```

| 字段 | 说明 |
| --- | --- |
| `Anchor` | `BattleFrame`：按战斗帧号；`BattleClock`：按倒计时折算的帧数（倒计时经过的时间除以战斗帧长）。黑屏期间倒计时不走，所以两者会不同 |
| `At` | 在该计数到达时执行，精确匹配 |
| `Kind` | `auto_mode`（`UnitId` 为 0，`Value` 为开关）、`ub_set_mode`（`UnitId` 与 `Value`）、`manual_ub`（`UnitId`，`Value` 为 false） |
| `UnitId` | 战斗中的角色 ID；六星转换后的角色使用转换后的 ID |

`ReplaceFutureOperations` 用新列表整体替换所有尚未执行的操作，空列表表示清空。同一时点的多个操作按列表顺序执行。

`ReadPlayerInputs()` 返回当前允许的目标角色（`PlayerUnitIds`）、可写入的最早时点（`MinimumBattleFrame`、`MinimumBattleClock`）和尚未执行的操作。早于下界的时点、不在场的角色会被拒绝。战斗结束后要先恢复较早的检查点才能再编辑。

请求里的 `Battles[i].Operations` 使用同一格式，在创建会话时作为初始的未来操作。

## 检查点

```csharp
using var checkpoint = session.Capture();
session.RunToEnd();
var first = session.ReadBattleResult();

session.Restore(checkpoint);       // 回到捕获时的状态，包括随机数、未来操作和脚本异常记录
session.ReplaceFutureOperations(otherOperations);
session.RunToEnd();
```

检查点是当前会话在内存中的完整快照，恢复后的推演与从头运行到同一时点再继续逐字节一致。检查点只能在创建它的会话里使用，不能序列化或跨进程传递；不再需要时 `Dispose` 释放内存。战斗结束后仍可恢复较早的检查点。

## UB 决策探索

探索模式把己方 UB 的释放时机交给调用方逐个决定，适合搜索出刀轴。敌方和召唤物照常自动行动。

```csharp
session.BeginUbExploration();
var status = session.AdvanceToUbDecision(22000);   // 推进到下一个可以放 UB 的帧，或用完给定帧数
while (status.Decision is { } decision)
{
    using var branch = session.CaptureUbDecision();          // 可选：保存这个决策点
    status = session.ChooseUb(decision.Id, decision.UnitIds[0]);   // 0 表示这一帧不放
    status = session.AdvanceToUbDecision(22000);
}
session.EndUbExploration();
```

| 成员 | 说明 |
| --- | --- |
| `BeginUbExploration()` | 清空未来操作并进入探索模式 |
| `AdvanceToUbDecision(frames)` | 停在下一个决策点之前的完整帧边界；`Decision` 为 null 时检查 `Completed` 和 `Exhausted` |
| `Decision.UnitIds` | 此刻可以放 UB 的角色 |
| `ChooseUb(id, unitId)` | 对当前决策作出选择并推进一帧；`unitId` 为 0 表示等待，之后仍可选择 |
| `CaptureUbDecision()` | 保存当前决策点，返回普通检查点，用 `Restore` 恢复 |
| `EndUbExploration()` | 回到普通推进，未来操作为空 |

探索模式下不能使用 `Step` 和 `ReplaceFutureOperations`。决策 ID 只对当前决策有效。

## 约束

- 一个进程同时只能有一个活动会话。需要并行时启动多个进程（Worker 方式天然如此）。
- 准备只能在没有活动会话时进行；准备出的产品只能用来创建一次会话。
- 资源文件在进程运行期间必须保持不变；更新资源前先结束使用它的进程。
- 会话结束（`Dispose`）后，进程内的随机数状态恢复到会话开始前。
- 黎明界没有战斗中操作，也不能使用 UB 决策探索。
