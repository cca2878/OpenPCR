# BattleEditor

BattleEditor 用来创建、查看、修改和校验 [战斗请求](../requests.md)。每次写入前都完整校验请求并执行准备阶段，失败时不改动已有文件。它不运行战斗，也不编辑战斗中操作。

下文的 `editor` 指 `dotnet tools/OpenPCR.BattleEditor/bin/Release/net10.0/OpenPCR.BattleEditor.dll`，定义方法见 [入门](../getting-started.md#1-构建)。`editor --help` 列出全部命令和选项。

## 查询数据

```bash
editor catalog --resources /data/openpcr-resources --master-version 202611101034 --kind units --query 日和莉
editor catalog --resources /data/openpcr-resources --master-version 202611101034 --kind clan-maps --id 1092
editor unit-info --resources /data/openpcr-resources --master-version 202611101034 --id 100101
```

`catalog` 的 `--kind` 可选 `units`、`enemies`、`backgrounds`、`clan-maps`、`equipment`、`stories`、`labyrinth-enemies`、`labyrinth-quests`、`labyrinth-relics`，用 `--query`、`--id`、`--limit`（默认 30）过滤。`unit-info` 列出角色的稀有度、Rank 与装备、技能和专武定义。

## 创建

```bash
editor create --resources /data/openpcr-resources --master-version 202611101034 \
  --preset trial-basic --units 100101,100201 --battle-id 1092 --phase 1 --order 2 \
  --output /tmp/battle.json
editor inspect --input /tmp/battle.json
```

`create` 需要版本、预设和 1～5 名角色。场景由玩法 ID 决定：公会战和训练场用 `--battle-id`、`--phase`、`--order`，黎明界用 `--quest-id`、`--difficulty`；敌人、时限和背景从场景推导。

| 预设 | 场景 |
| --- | --- |
| `trial-basic` | 训练场 |
| `clan-rehearsal-basic` | 公会战模拟战，BOSS 剩余 80% HP，允许四倍速 |
| `labyrinth-basic` | 黎明界普通／困难关卡，所列角色作为持有的 USER 角色 |

预设的基础养成：玩家等级 100，角色等级 100、3 星、Rank 1，基础技能等级与角色等级相同，没有装备、专武、EX 装备、剧情、队伍强化和支援；`ChangeRarity` 开放，其余三个开关未开放；seed 12345，开场手动、1 倍速、无 SET，开启全部日志类型。创建时可以同时带上下文的养成和场景选项。

## 修改

```bash
editor unit-add  --input /tmp/battle.json --resources /data/openpcr-resources --output /tmp/battle.json \
  --id 100301 --slot 5 --level 100 --rarity 4 --rank 3 --skills 100 --equipment all --enhance 1
editor unit-edit --input /tmp/battle.json --resources /data/openpcr-resources --output /tmp/battle.json \
  --id 100101 --level 90 --skills 90
editor party     --input /tmp/battle.json --resources /data/openpcr-resources --output /tmp/battle.json \
  --units 100101,0,100301
editor scene     --input /tmp/battle.json --resources /data/openpcr-resources --output /tmp/battle.json \
  --seed 61281661 --team-level 120 --fps 60 --skill-sync true
editor stories   --input /tmp/battle.json --resources /data/openpcr-resources --output /tmp/battle.json \
  --ids 1001002,1001003
editor validate  --input /tmp/battle.json --resources /data/openpcr-resources
```

- 输入和输出可以是同一个文件。用 `--dry-run true` 代替 `--output` 时只校验、不写文件。
- `unit-add`／`unit-edit` 的养成选项：`--level`、`--rarity`、`--battle-rarity`、`--rank`、`--skills`、`--equipment none|all`、`--enhance`、`--slot 1..5`。`--equipment all` 按所选 Rank 生成六个装备槽；已有装备时改 Rank 必须同时指定 `--equipment`。修改等级不会连带修改技能等级。
- `party` 按顺序填入五格，不足补 0；0 为空位，1 是训练场支援格。`--battle N` 选择第几场。
- `scene` 修改 seed、开场 AUTO／速度／SET、玩家等级、帧率、四个 `Releases` 开关，以及公会战和训练场的场景、BOSS HP、四倍速、不死模式。
- `unit-remove` 删除持有角色，须先把它移出编队。

## 任意字段

没有专用命令的字段用 JSON Pointer 修改，仍做完整校验：

```bash
editor set --input /tmp/battle.json --resources /data/openpcr-resources --output /tmp/battle.json \
  --path /Player/unit_list/0/unit_level --value 120
editor set --input /tmp/battle.json --resources /data/openpcr-resources --output /tmp/battle.json \
  --patch changes.json
```

`--value` 是 JSON 值。互相依赖的字段用 `--patch` 一次修改，文件内容形如 `[{"Path":"/Battles/0/Seed","Value":123},{"Path":"/ClanBattle/phase","Value":2}]`，任一项或最终请求不合法时整批都不写入。

## 黎明界

```bash
editor create --resources /data/openpcr-resources --master-version 202611101034 --preset labyrinth-basic \
  --units 100101,100201 --quest-id 770110101 --difficulty 2 --output /tmp/labyrinth.json
editor labyrinth --input /tmp/labyrinth.json --resources /data/openpcr-resources --output /tmp/labyrinth.json \
  --difficulty 2 --alpha-rupee 100 --relics /tmp/relics.json
editor labyrinth --input examples/battles/labyrinth-ex.json --resources /data/openpcr-resources --output /tmp/ex.json \
  --ex-party 1 --party-units 100201,100101 --party-speed 2 --party-set none --ex-seeds 1,2,3
```

| 选项 | 作用 |
| --- | --- |
| `--quest-id`、`--difficulty`、`--alpha-rupee`、`--reinforcement-nodes IDS\|none` | 修改对应字段 |
| `--unit-sources`、`--relics`、`--ex-state` | 从 JSON 文件整体替换 `unit_list`、`relic_list`、`start_state` |
| `--party-units`、`--party-auto`、`--party-speed`、`--party-set` | 修改一场的编成和开场设置；EX 用 `--ex-party 0\|1\|2` 选队 |
| `--ex-seeds A[,B[,C]]` | 按队写 seed |

编队只能用 `Labyrinth.unit_list` 声明的角色。NPC 通过 `--unit-sources` 提供 `{unit_id, unit_type: 2, unit_data}`，`unit_data` 是服务器对象。在普通关卡和 EX 之间切换要同时改关卡和 `Battles` 的项数，用 `set --patch` 一次完成。

## 输出

成功时 stdout 输出 `{"Ok": true, "Result": ...}`，写入和预览的结果包含改动过的 JSON Pointer 列表 `ChangedPaths`。失败时 stderr 输出 `{"Ok": false, "Error": ..., "Message": ...}`。

退出码：0 成功，1 请求或修改被拒绝，2 命令行无效。

`validate` 通过表示请求能被解析、资源检查和准备阶段都已完成；完整战斗还要用 Runner 运行。
