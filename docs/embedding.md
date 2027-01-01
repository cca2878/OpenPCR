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

## 运行整场

C# 调用方用 `new BattleSimulator(resources, masterVersion)` 绑定只读资源根和主数据版本。一个环境可连续运行多份请求，各请求独立提供玩家数据和设备设置。每局默认最多运行 50,000 个宿主帧，可在调用时用 `maxEngineFrames` 指定。

| 请求 | 单局／整场 | 运行结果 |
| --- | --- | --- |
| `ClanBattleRequest`、`ClanTrialRequest` | 会战或训练场：期次、阶段、BOSS 序号和一个 `BattleRound` | `BattleReport<ClanBattleSettlement>`，结算含总伤害 |
| `ArenaRequest` | 对手等级与强化、1 个 `ArenaDuel`（双方编成、seed 和速度） | `BattleReport<ArenaWaveSettlement>`，结算含双方 HP 和伤害 |
| `GrandArenaRequest` | 同一个对手的 2～3 个有序 `ArenaDuel` | `GrandArenaResult`，含逐局结算、当前比分和整场状态 |
| `LabyrinthRequest` | 关卡和有序编成，EX 可指定续战状态 | `LabyrinthChallengeResult`，含普通或 EX 逐队结算、续战输入及最终结算 |

例如，给定账号和设备设置，可以直接构造一场镜像 JJC：

```csharp
using OpenPCR.Host;

var simulator = new BattleSimulator(resources, masterVersion);
var hiyori = new BattleCharacter(100101, Level: 100, Rarity: 3, Rank: 7, Skills: skills);   // skills 为具体技能
var duel = new ArenaDuel(new BattleParty(hiyori), new BattleParty(hiyori with { Level = 120 }), seed, Speed: 2);
var request = new ArenaRequest(player, settings, OpponentTeamLevel: 120, [duel]);
var result = simulator.Run(request);
if (result.Settlement is { } wave)
    Console.WriteLine($"{wave.Result}, 剩余 {wave.RemainTime} 毫秒");
```

`BattlePlayer` 提供账号等级、开放开关、日志设置、剧情、队伍强化和 EX 库存。普通队伍直接接收 `BattleCharacter`，按传入顺序排入五格，空位可用 null 表示。请求中的值都是具体值：`CharacterSkills` 是技能 ID、等级和槽号的条目。带自由技能或已知技能身份的服务器记录可经 `BattleCharacter.FromUnit` 导入。

## 声明

不需要逐项给出养成时，用 `CharacterDeclaration` 写角色，再由 `GrowthResolver` 按部署的 masterdata 展开成 `BattleCharacter`。取值规则与 JSON 的 [声明](requests.md#声明) 相同。

```csharp
using var growth = simulator.OpenGrowth();
int team = growth.MaxTeamLevel;                                       // 队伍等级上限
var party = new BattleParty(
    growth.Character(CharacterDeclaration.Max(135101), team),          // 各项都取最大值，等级按队伍等级
    growth.Character(CharacterDeclaration.Max(133001) with { Rank = 38 }, team),   // 装备按 Rank 38 填
    growth.Character(new CharacterDeclaration(100101, 100, 3, 7)
    {
        SkillLevels = new(MaxOr.Max, [MaxOr.Max, 200], [MaxOr.Max]),   // 逐槽，Max 为角色等级
        ExEquipment = [new(0, 4107401, MaxOr.Max, []), new(0, MaxOr.Max, MaxOr.Max, []), new(0, 0, 0, [])],   // 指定装备强化取满；该部位【行会】金装
        UniqueEquipment = [new(MaxOr.Max, true, MaxOr.Max) { Rank = 5 }]                                       // 停在 R5 的最高等级
    }, team));
var maxPlayer = player with { TeamLevel = team, ReadStoryIds = growth.Stories(party.Slots.OfType<BattleCharacter>()) };
var findings = simulator.Check(request);                              // 游戏不允许的养成，只报告
```

- `CharacterDeclaration` 的成员与 `BattleCharacter` 相同；可声明的成员是 `MaxOr<int>` 或 `MaxList<T>`，接受具体值、集合表达式或 `MaxOr.Max`。装备列表的元素是 `EquipmentSlot`、`UniqueEquipmentSlot`、`ExEquipmentSlot`，`Raw*` 值可直接放进列表。`BattleCharacter` 可隐式转为声明，便于在已有角色上改几项。
- 技能写 `Skills`（具体条目）或 `SkillLevels`（等级，可为 Max）之一。
- `growth.Character(声明, 队伍等级)` 的队伍等级是该角色所属一方的；省略时用队伍等级上限。
- `simulator.Check` 只报告，准备和运行照常接受超出游戏限制的值。

PJJC 的 `ArenaDuel` 分别接收双方的 `BattleParty`、seed 和速度，对手等级和强化在 `GrandArenaRequest` 中给一次。两队打平且缺少第三队时，整场状态为 `MissingParty`，比分为 1:1。黎明界在 `LabyrinthContext.Roster` 声明包括未出战成员在内的玩法持有名单，各 `LabyrinthRound` 按 ID 选择其中角色。

请求文件是这些类型的 JSON：v3 文档用 `BattleDocument.Read(path, resources)` 或 `BattleDocument.Parse(json, resources)` 读取，读取时展开其中的声明，`BattleDocument.Create(masterVersion, request).ToJson()` 写出。用 `simulator.Import(document)` 校验文档声明的主数据版本并取得玩法请求；`BattleRunner.Run(document, options)` 直接执行文档并返回 [v3 整场结果](results.md#v3)，序列结果可用 `BattleResultDocument.From(request, sequence.ReadResult())` 转换。v2 文件用 `BattleRequest.Read` 读取，`Upgrade()` 转为 v3 文档，`simulator.Import` 和 `BattleRunner.Run` 同样接受 v2 文档。

## 从服务器响应生成输入

服务器导入组件把响应转换为账号、角色、黎明界上下文、各队 seed、竞技场对手和训练场支援。编成、开场设置和设备设置由调用方决定。使用下例时，在源码项目中额外引用 [OpenPCR.ServerImport](../src/OpenPCR.ServerImport/OpenPCR.ServerImport.csproj)。`OpenPCR.Host` 包只包含推演所需的程序集。也可用 [Runner import](tools/runner.md#import) 先转换响应。

```xml
<ItemGroup>
  <ProjectReference Include="../OpenPCR/src/OpenPCR.ServerImport/OpenPCR.ServerImport.csproj" />
</ItemGroup>
```

```csharp
using OpenPCR.ServerImport;

var account = ServerAccount.Read(ServerResponse.Read("load_index.json"), ServerResponse.Read("home_index.json"));
var context = ServerLabyrinth.Context(account, ServerResponse.Read("labyrinth_top.json"), ServerResponse.Read("labyrinth_resume.json"));
int seed = ServerLabyrinth.Seed(ServerResponse.Read("labyrinth_battle_start.json"));
var request = new LabyrinthRequest(ServerLabyrinth.Player(account, context), settings, context,
    [new LabyrinthRound([100101, 100201, 0, 0, 0], new BattleOpening(false, 1, []), seed)]);
```

| 类型 | 输入的响应 | 结果 |
| --- | --- | --- |
| `ServerResponse` | 一份响应：`{data_headers, data}`、记录了 `response` 的交换，或只有 `data` | `Data` 与 `data_headers.servertime` |
| `ServerAccount` | `load/index`、`home/index` | `Player` 与 `Units`；`PlayerFor(characters)` 只保留这些角色装备的 EX 装备 |
| `ServerLabyrinth` | `labyrinth/top`、`labyrinth/resume`、`battle_start`、`boss_battle_start` | `LabyrinthContext`、本场 seed、EX 各队的 `LabyrinthRound` |
| `ServerArena` | `arena/info` 或 `arena/search`、`arena/start`、`grand_arena/start` | `ArenaOpponent`（对手等级、防守队、强化）与 seed；公主竞技场的对手等级、强化和各局 |
| `ServerTrial` | 训练场支援列表 | `RawSupportUnit`，用于 `BattleParty.WithSupport` |

`ServerAccount.Read` 优先使用显式的 `serverTime`，其次使用 `load/index` 的 `data_headers.servertime`，单位为 Unix 秒。`load/index` 的 `crcb` 为正时必须提供其中一项，服务器时间达到 `crcb` 时开启 [`ConnectRankForClanBattle`](requests.md#releases)。`crcb` 缺失或非正时该开关关闭，`ServerAccount.ServerTime` 可以为空。骑士强化取决于主线进度和队伍等级。

黎明界的关卡默认取 `labyrinth/resume` 的 `status.quest_id`，不在关卡上时由调用方给出。EX 的 `seed_list` 按顺序对应非空编队。同一角色被多名成员出借时，按出借者的 viewer ID 选择支援。命令行用法见 [Runner](tools/runner.md#import)。

## 核对持有角色的战力

```csharp
int power = simulator.CalculateCharacterPower(player, hiyori);
Console.WriteLine(power);
```

这个整数对应客户端账号中该角色的 `UniqueData.Power`。使用实际出战星级、账号已读剧情、角色技能、装备和普通 EX 槽。骑士与职能的场内加成、会战限级和会战专用 EX 槽不计入个人战力。可在没有活动会话时独立查询，只需该版本的 masterdata。

## 逐场控制

`BattleSequence` 按请求逐场运行；黎明界 EX 每队一场，公主竞技场打到任一侧两胜：

```csharp
using var sequence = simulator.Start(request);
sequence.Current.Step(400);         // 当前场推进至多 400 个宿主帧
if (sequence.CanAdvance) sequence.Advance();   // 当前队已结束，整场未决
BattleSequenceResult result = sequence.RunToEnd();
```

`Start` 固定调用时的输入，`ReadResult()` 返回可独立使用的结果。状态包含 `Running`、`ReadyToAdvance`、`Completed`、`FrameLimitReached`、`MissingParty` 和 `Faulted`。切局会释放上一局的会话和检查点；下一局创建失败时会抛出原始异常。此时 `Index` 指向失败局，`TransitionError` 保留原因，`ReadResult()` 仍可取回已完成的局。`Current` 只在有活动局时可用。

## 单场会话

需要逐帧控制一场战斗时，先准备，再创建会话：

```csharp
var prepared = simulator.Prepare(request);
using var session = simulator.CreateSession(prepared);

session.Step(600);
BattleProgress progress = session.Progress;   // EngineFrame、BattleFrame、TimeRemaining、Result
session.RunToEnd();                           // 运行到结束或用完帧预算
if (session.Completed)
{
    BattleWaveResult entry = session.ReadEntry();   // 本局的结果、玩法结算和可用的 EX 续战状态
}
```

`Prepare` 返回单局产品及本局的执行设置。默认准备第一局或 EX 指定的续战队；竞技场也可调用 `simulator.Prepare(request, index)` 指定一局。一次性跑完这局可用 `simulator.Run(prepared)`。使用相同的资源根和版本消费准备产品。产品只能消费一次，重复运行须重新准备。

`Exhausted` 表示已用完帧预算。准备阶段完成养成计算和资源检查，创建会话时还会检查产品与当前部署及运行环境的兼容性。

`BattleSession.Create` 的可选参数：

| 参数 | 说明 |
| --- | --- |
| `execution` | 高级产品注入入口 `Create(inputs, options, execution)` 的显式操作计划；`simulator.CreateSession(prepared)` 使用准备时的计划 |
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
| `Anchor` | `BattleFrame`：按战斗帧号，与战斗日志的帧号相同；`BattleClock`：按倒计时折算的帧数（倒计时经过的时间除以战斗帧长），与攻略的时刻相同。黑屏期间倒计时不走，所以两者会不同 |
| `At` | 操作作用于哪一帧：生效于第一个帧号（`BattleFrame`）或倒计时帧数（`BattleClock`）不早于 `At` 的战斗帧 |
| `Kind` | `auto_mode`（`UnitId` 为 0，`Value` 为开关）、`ub_set_mode`（`UnitId` 与 `Value`）、`manual_ub`（`UnitId`，`Value` 为 false） |
| `UnitId` | 战斗中的角色 ID；六星转换后的角色使用转换后的 ID |

例如 `BattleFrame` 的 `At: 2000` 作用于第 2000 帧，这一帧放出的 UB 在日志里记为第 2000 帧；`BattleClock` 的 `At: 600` 作用于倒计时第一次到 600 的那一帧；黑屏期间倒计时不走，这时提交的当前倒计时帧数作用于下一帧。开局 AUTO、SET 在第一帧之前生效，`At` 为 0 的操作在它们之后作用于第一帧。

`ReplaceFutureOperations` 用新列表整体替换所有尚未执行的操作，空列表表示清空。同一帧生效的操作先执行 `BattleFrame` 锚点、再执行 `BattleClock` 锚点，各自按 `At`、再按列表顺序。

`ReadPlayerInputs()` 返回当前允许的目标角色（`PlayerUnitIds`）、可写入的最早时点（`MinimumBattleFrame` 是下一帧的帧号，`MinimumBattleClock` 是当前的倒计时帧数）、最近一次执行操作的那一帧（`LastAppliedBattleFrame`、`LastAppliedBattleClock`，开局控制记为 0）和尚未执行的操作。早于下界的时点、不在场的角色会被拒绝。战斗结束后要先恢复较早的检查点才能再编辑。

请求里的 `Battles[i].Operations` 使用同一格式，`UnitId` 省略时为 0，`Value` 省略时为 false，在创建会话时作为初始的未来操作。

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
| `AdvanceToUbDecision(frames)` | 以宿主帧为预算，停在下一个决策点之前的完整宿主帧边界。`Decision` 为 null 时检查 `Completed` 和 `Exhausted` |
| `Decision.UnitIds` | 此刻可以放 UB 的角色 |
| `Decision.BattleFrame`、`Decision.TimeRemaining` | 这个决策所在那一帧的帧号和扣过本帧之后的剩余时限；选择放 UB 时，日志里这发 UB 就记在这一帧 |
| `ChooseUb(id, unitId)` | 选择后推进一个宿主帧。`unitId` 为 0 表示等待。启用 `UbSkipMode` 时，一个宿主帧可能推进多个战斗帧 |
| `CaptureUbDecision()` | 保存当前决策点，返回普通检查点，用 `Restore` 恢复 |
| `EndUbExploration()` | 回到普通推进，未来操作为空 |

探索模式下不能使用 `Step` 和 `ReplaceFutureOperations`。决策 ID 只对当前决策有效。

## 约束

- 一个进程同时只能有一个活动会话。需要并行时启动多个进程（Worker 方式天然如此）。
- 准备只能在没有活动会话时进行；准备出的产品只能用来创建一次会话。
- 资源文件在进程运行期间必须保持不变；更新资源前先结束使用它的进程。
- 会话结束（`Dispose`）后，进程内的随机数状态恢复到会话开始前。
- `SupportsPlayerOperations` 标识玩法是否支持修改场内操作和 UB 探索。会战与训练场支持这些操作；竞技场和黎明界使用请求中的开场设置。
