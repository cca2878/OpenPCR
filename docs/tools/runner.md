# Runner

Runner 是 OpenPCR 的命令行入口：运行请求、检查请求、转换请求版本、从游戏服务器的响应生成请求的组成部分，以及作为子进程供其它语言调用。请求本身是 C# 请求类型的 JSON，构造和修改见 [战斗请求](../requests.md) 与 [嵌入使用](../embedding.md)。

下文的 `runner` 指 `dotnet tools/OpenPCR.Runner/bin/Release/net10.0/OpenPCR.Runner.dll`，定义方法见 [入门](../getting-started.md#1-构建)。`runner --help` 列出全部命令和选项，`runner --version` 输出 OpenPCR 版本和游戏目标（见 [版本](../versioning.md)）。

| 命令 | 作用 |
| --- | --- |
| `run` | 运行请求的全部战斗，stdout 为与请求同版本的 [战斗结果](../results.md) |
| `validate` | 读取请求并完成准备，不运行；列出超出游戏限制的养成 |
| `resolve` | 展开请求中的声明，写出只含具体值的 v3 文档 |
| `upgrade` | 把 v2 请求转为 v3 文档 |
| `import` | 从游戏服务器的响应生成 v3 请求的组成部分 |
| `worker` | JSON Lines 子进程，见 [Worker 协议](../worker-protocol.md) |
| `schema` | 写出或核对请求和时钟的 JSON Schema |

退出码：0 成功，1 请求、响应或资源被拒绝，2 命令行无效；`run` 另用 3 表示某场用完帧预算。

## run

```bash
runner run --resources /data/openpcr-resources --request examples/battles/trial.json --max-engine-frames 20000 \
  [--csv-dir /tmp/logs] [--clock clock.json]
```

`--csv-dir` 为每场写出 `battle-<序号>.csv`，`--clock` 指定 [Update 时钟](../schemas/battle-clock.schema.json)。进度逐行写到 stderr。公主竞技场在两局打平且缺少第三队时，v3 写出 `Status=MissingParty` 的结果，v2 只报告错误。两者都以 1 退出。

## validate

```bash
runner validate --resources /data/openpcr-resources --request examples/battles/grand-arena.json
```

读取 v3 或 v2 请求，核对资源版本，并完成准备阶段：竞技场准备每一局，其它玩法准备第一场（黎明界 EX 为起始队）。EX 后续各队从前一队的结果开始，只能在运行中准备。成功时 stdout 列出每个已准备的战斗，以及 `Findings`：展开 [声明](../requests.md#声明) 后游戏不允许的养成，规则见 [养成校验](../requests.md#养成校验)。发现项不影响请求是否有效，退出码仍为 0。

## resolve

```bash
runner resolve --resources /data/openpcr-resources --request request.json [--output resolved.json]
```

读取 v3 或 v2 请求，按请求的资源版本展开[声明](../requests.md#声明)（`"Max"`、`SkillLevels`），输出只含具体值的 v3 文档。`resolve` 和 `upgrade` 均按当前契约重新序列化，省略[退役开关](../requests.md#releases)和指定为默认不写出的字段。

## upgrade

```bash
runner upgrade old-request.json > request.json
```

将 v2 请求转换为等价的 v3 请求。v3 文档用 `resolve` 重写。

## import

`import` 读取游戏服务器的响应，输出 v3 请求的组成部分，即对应 C# 类型的 JSON。它不组装整份请求：编成、开场设置和设备设置由调用方决定。

```bash
runner import account     --load load_index.json --home home_index.json [--units 100101,100201] --output account.json
runner import labyrinth   --load load_index.json --home home_index.json --top labyrinth_top.json --resume labyrinth_resume.json
runner import seeds       --boss-battle-start labyrinth_boss_battle_start.json
runner import arena       --search arena_info.json --viewer-id 1234567890 --start arena_start.json
runner import grand-arena --start grand_arena_start.json
runner import support     --list support_unit_list.json --unit-id 106801 --owner-viewer-id 1234567890
```

| 种类 | 输出 |
| --- | --- |
| `account` | `ServerTime`、`Player`、`Units`。给 `--units` 时只输出这些角色，`Player.ExInventory` 只保留它们装备的 EX 装备 |
| `labyrinth` | `ServerTime`、`Player`、`Labyrinth`。关卡取 `resume` 的 `status.quest_id`，不在关卡上时用 `--quest-id` 指定 |
| `seeds` | `Seeds`：普通／困难关卡一个，EX 按顺序对应非空编队 |
| `arena` | `Opponent`；给 `--start` 时带对手的队伍强化和 `Seed` |
| `grand-arena` | 对手等级、队伍强化和按局号排列的 `Waves`：`Seed`、`Defenders`、己方出战角色 ID |
| `support` | `Support`；同一角色有多名出借者时用 `--owner-viewer-id` 选择 |

响应文件可以是 `{data_headers, data}`、记录了 `response` 的交换，或只有 `data`。`account` 和 `labyrinth` 优先使用 `--server-time` 指定的 Unix 秒，其次使用 `load/index` 的 `data_headers.servertime`。当 `load/index` 的 `crcb` 为正时，必须提供其中一项以确定 [`ConnectRankForClanBattle`](../requests.md#releases) 的值。`crcb` 缺失或非正时可以省略时间。不加 `--output` 时输出到 stdout。C# 中的同名能力见 [嵌入使用](../embedding.md#从服务器响应生成输入)。

## schema

```bash
runner schema --write docs/schemas
runner schema --check docs/schemas
```

Schema 由读取请求的代码生成：`battle-document.schema.json`（v3）、`battle-request.schema.json`（v2）和 `battle-clock.schema.json`。`--check` 在文件与代码不一致时以 1 退出。
