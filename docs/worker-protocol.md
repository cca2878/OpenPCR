# Worker 协议

`OpenPCR.Runner worker` 在一个进程里串行处理 JSON Lines 命令，供任意语言的程序把 OpenPCR 当作子进程使用。各命令的语义与 C# 接口相同，见 [嵌入使用](embedding.md)。

```bash
dotnet tools/OpenPCR.Runner/bin/Release/net10.0/OpenPCR.Runner.dll worker
```

## 消息

stdin 每行一个请求，stdout 每行一个响应。进度和诊断写到 stderr，客户端要持续读取 stderr 或让它继承终端，否则缓冲区写满后进程会阻塞。stdin 关闭（EOF）时释放全部状态并退出。

```json
{"id":1,"command":"status"}
```

```json
{"id":1,"ok":true,"result":{...}}
{"id":1,"ok":false,"error":{"code":"InvalidOperationException","message":"Create a session first.","faulted":false}}
```

- `id` 是字符串或数字，原样返回；请求与响应的对应由客户端负责。无法解析的消息返回 `id` 为 null 的错误。
- `command` 和参数名区分大小写。参数放在 `arguments` 对象里；`request` 参数是完整的请求对象（v3 或 v2，按 `Schema` 区分），不是文件路径。
- 任意层的重复键都被拒绝。
- `error.code` 是错误类型名，`message` 用于诊断。`faulted` 为 true 时会话已不可用，先 `dispose` 再重新创建。

## 创建会话

| command | arguments | 结果 |
| --- | --- | --- |
| `create` | `request` 或 `preparedId`（二选一）；`options`；可选 `clock` | 给 `request` 时准备并创建整个序列；给 `preparedId` 时用已准备的产品建场。返回状态 |
| `prepare` | `request`；`resources`（资源根） | 准备一场战斗，返回 `preparedId`、`masterVersion`。普通竞技场可使用单场句柄；公主竞技场及黎明界 EX 使用 `create(request)` |
| `drop-prepared` | `preparedId` | 释放未使用的准备结果 |

`options` 形如 `{"Resources":"/data/openpcr-resources","MaxEngineFrames":20000}`。`clock` 是完整的 [Update 时钟](schemas/battle-clock.schema.json) 对象，省略时为每秒 60 次。

同一进程只有一个活动会话。没有会话时可以先准备多份产品，再逐个创建、运行、释放。`preparedId` 被 `create` 取用后即失效，建场失败也需要重新准备。

## 运行、操作与检查点

| command | arguments | 结果 |
| --- | --- | --- |
| `version` | | `{version, gameTarget}`：OpenPCR 版本和游戏目标，见 [版本](versioning.md)。不需要会话 |
| `status` | | `{faulted, progress, completed, exhausted, index, runCompleted}`：当前场的进度、是否结束、是否用完预算、当前场序号、整个序列是否结束 |
| `step` | `frames`（正整数） | 推进至多指定的宿主帧数，返回状态。黎明界 EX／公主竞技场在本局已结束、整场未决时先切到下一队 |
| `run` | | 运行到序列结束或当前场用完预算，返回状态。公主竞技场两局打平且缺少第三队时返回错误，仍可用 `result` 读取已完成的两局 |
| `result` | | 整份请求的 [战斗结果](results.md)，版本与请求相同；序列未结束时 v3 的 `Status` 不是 `Completed`，v2 的 `Completed` 为 false |
| `battle-result` | | 当前场的 `Battle` 部分，含日志和随机数状态 |
| `sequence-state` | | 黎明界 EX 当前队开始时的状态（`LabyrinthExState`），字段名随请求版本。`ClearTypes` 元素写枚举名称 |
| `terminal-trace` | | 当前场结束流程中各事件发生时的帧号、波次和剩余时间，用于判断结算在哪一帧产生 |
| `inputs` | | 当前允许的目标角色、可写入的最早时点和尚未执行的操作 |
| `replace-operations` | `operations`（完整的未来操作数组） | 整体替换尚未执行的操作，返回更新后的 `inputs` |
| `capture` | | `{checkpointId, objectCount, progress}`：在进程内保存检查点 |
| `restore` | `checkpointId` | 恢复到检查点，返回状态 |
| `drop-checkpoint` | `checkpointId` | 释放检查点 |
| `dispose` | | 释放活动会话和它的全部检查点，保留未使用的准备结果 |
| `shutdown` | | 返回响应后进程以 0 退出 |

操作元素的格式与 C# 的 `PlayerOperation` 相同，见 [战斗中操作](embedding.md#战斗中操作)：

```json
{"Anchor":"BattleClock","At":600,"Kind":"manual_ub","UnitId":100101,"Value":false}
```

黎明界 EX 或公主竞技场切到下一队时，之前的检查点全部释放。黎明界和竞技场会话不接受 `replace-operations` 和 UB 探索命令。

## UB 决策探索

| command | arguments | 结果 |
| --- | --- | --- |
| `begin-ub-exploration` | | 清空未来操作并进入探索模式 |
| `ub-status` | | 探索状态，含当前决策 |
| `advance-ub-decision` | `frames`（正整数） | 推进到下一个决策点或用完给定宿主帧数。`Decision` 可以为 null，此时检查完成与预算状态 |
| `choose-ub` | `decisionId`；`unitId` | 推进一个宿主帧。开启 `UbSkipMode` 时可能推进多个战斗帧。`unitId` 取 `Decision.UnitIds` 中的值或 0，0 表示等待 |
| `end-ub-exploration` | | 回到普通推进，未来操作为空 |

探索模式下不能使用 `step`、`run` 和 `replace-operations`。`capture` 只能在已取得决策的时点调用，返回的检查点用 `restore` 恢复。

## 示例

[worker_session.py](../examples/worker_session.py) 是只依赖 Python 3 标准库的最小客户端：准备、建场、捕获检查点、运行、恢复后再运行，比较两次的结果和日志。

```bash
python examples/worker_session.py \
  --runner tools/OpenPCR.Runner/bin/Release/net10.0/OpenPCR.Runner.dll \
  --resources /data/openpcr-resources --request examples/battles/trial.json \
  --max-engine-frames 5000
```

成功时输出包含 `"Completed": true` 和 `"CheckpointReplayEqual": true`。
